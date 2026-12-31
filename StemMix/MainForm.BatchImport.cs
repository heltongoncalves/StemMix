using System.Drawing;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using NAudio.Wave;
using StemMix.Models;
using StemMix.Services;

namespace StemMix;

public partial class MainForm
{
    [ModuleInitializer]
    internal static void InitBatchImport() => Application.Idle += BatchMenuScan;

    private static void BatchMenuScan(object? sender, EventArgs e)
    {
        var form = Application.OpenForms.OfType<MainForm>().FirstOrDefault();
        if (form is null) return;
        Application.Idle -= BatchMenuScan;

        var item = new ToolStripMenuItem("Importar pasta de MP3...") { ForeColor = Color.Gainsboro };
        item.Click += (_, _) => form.ImportFolder();
        var items = form.fileMenu.DropDownItems;
        items.Insert(items.IndexOf(form.importYouTubeMenu) + 1, item);
    }

    private void ImportFolder()
    {
        if (!ConfirmSaveChanges() || !ConfirmPlaylistChanges()) return;

        using var picker = new FolderBrowserDialog { Description = "Escolha a pasta com os MP3" };
        if (picker.ShowDialog(this) != DialogResult.OK) return;

        var folder = Path.TrimEndingDirectorySeparator(picker.SelectedPath);
        var folderName = Path.GetFileName(folder).TrimEnd(' ', '.');
        var files = Directory.GetFiles(folder)
            .Where(f => f.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => f, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();

        if (files.Length == 0 || folderName.Length == 0 ||
            folderName.Equals("Playlists", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show(this, "Escolha uma pasta com arquivos MP3 (nao use a raiz do disco nem uma pasta chamada Playlists).",
                "StemMix", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        controller.Mixer?.Pause();
        var batch = new ProjectService(Path.Combine(projectService.WorkspacePath, folderName));
        var imported = new List<ProjectPlaylistItem>();
        var errors = new List<string>();
        var cancel = false;
        var running = true;

        using var window = new Form
        {
            Text = "Importando pasta", ClientSize = new Size(LogicalToDeviceUnits(460), LogicalToDeviceUnits(130)),
            FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false, MinimizeBox = false,
            BackColor = Color.FromArgb(35, 35, 35), ForeColor = Color.Gainsboro
        };
        var label = new Label
        {
            Dock = DockStyle.Top, Height = LogicalToDeviceUnits(52),
            AutoEllipsis = true, UseMnemonic = false, Padding = new Padding(8)
        };
        var bar = new ProgressBar
            { Dock = DockStyle.Top, Height = LogicalToDeviceUnits(24), Maximum = files.Length * 100 };
        var stop = new Button
        {
            Dock = DockStyle.Bottom, Height = LogicalToDeviceUnits(32),
            Text = "Cancelar (apos a musica atual)", FlatStyle = FlatStyle.Flat
        };
        stop.Click += (_, _) => { cancel = true; stop.Enabled = false; };
        window.Controls.Add(bar);
        window.Controls.Add(label);
        window.Controls.Add(stop);
        window.FormClosing += (_, e) =>
        {
            if (!running) return;
            e.Cancel = true;
            cancel = true;
            stop.Enabled = false;
        };

        window.Shown += async (_, _) =>
        {
            for (var i = 0; i < files.Length && !cancel; i++)
            {
                var index = i;
                var name = Path.GetFileName(files[i]);
                var header = $"{i + 1}/{files.Length}: {name}";
                label.Text = header;
                bar.Value = index * 100;
                var progress = new Progress<string>(message =>
                {
                    var match = Regex.Match(message, @"(\d{1,3})%");
                    if (!match.Success || window.IsDisposed) return;
                    var percent = Math.Min(99, int.Parse(match.Groups[1].Value));
                    var value = index * 100 + percent;
                    if (value <= bar.Value) return;
                    bar.Value = value;
                    label.Text = $"{header} ({percent}%)";
                });

                try
                {
                    var project = await Task.Run(() => batch.PrepareForSeparation(files[index]));
                    var projectFile = batch.GetProjectFilePath(project.DirectoryPath);
                    if (!File.Exists(projectFile))
                    {
                        var demucs = new DemucsService(
                            string.IsNullOrWhiteSpace(demucsExecutablePath) ? null : demucsExecutablePath);
                        var output = Path.Combine(project.DirectoryPath, "stems");
                        var separated = await Task.Run(() => demucs.SeparateAsync(
                            project.SourcePath, output, progress, CancellationToken.None));
                        batch.SaveProject(project.DirectoryPath, project.SourcePath, separated,
                            1f, 0f, new float[10], true);
                    }

                    projectService.TouchRecentProject(projectFile);
                    using var reader = new AudioFileReader(project.SourcePath);
                    imported.Add(new ProjectPlaylistItem
                    {
                        ProjectFile = projectFile,
                        ProjectName = project.Name,
                        Duration = reader.TotalTime
                    });
                }
                catch (Exception ex)
                {
                    errors.Add($"{name}: {ex.Message}");
                }

                bar.Value = (index + 1) * 100;
            }

            running = false;
            window.Close();
        };
        window.ShowDialog(this);

        try
        {
            if (imported.Count > 0)
            {
                playlistService.Save(folderName, imported);
                RefreshSavedPlaylists(folderName);
                LoadPlaylistByName(folderName, confirmChanges: false);
            }
            RefreshRecentProjects();
        }
        catch (Exception ex)
        {
            ShowError("Os projetos foram criados, mas houve erro na playlist.", ex);
        }

        var summary = $"{imported.Count} de {files.Length} musica(s) na playlist '{folderName}'.";
        if (errors.Count > 0)
            summary += "\n\nFalhas:\n" + string.Join("\n", errors.Take(10));
        MessageBox.Show(this, summary, "StemMix", MessageBoxButtons.OK,
            errors.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
    }
}
