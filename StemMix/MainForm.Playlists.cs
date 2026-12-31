using System.Drawing;
using StemMix.Models;

namespace StemMix;

public partial class MainForm
{
    private void RenamePlaylist_Click(object? sender, EventArgs e)
    {
        using var dialog = new Form
        {
            Text = "Renomear playlist",
            Width = 360,
            Height = 140,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent
        };
        var textBox = new TextBox { Left = 12, Top = 12, Width = 320, Text = currentPlaylistName ?? "" };
        var ok = new Button { Text = "OK", Left = 172, Top = 48, Width = 75, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancelar", Left = 257, Top = 48, Width = 75, DialogResult = DialogResult.Cancel };
        dialog.Controls.Add(textBox);
        dialog.Controls.Add(ok);
        dialog.Controls.Add(cancel);
        dialog.AcceptButton = ok;
        dialog.CancelButton = cancel;
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var newName = textBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(newName)) return;
        currentPlaylistName = newName;
        playlistIsDirty = true;
        MarkPlaylistDirty();
        RefreshSavedPlaylists(newName);
    }
    
    private void AddCurrentProjectToPlaylist_Click(object? sender, EventArgs e)
    {
        if (stems is null || currentProjectDirectory is null)
        {
            MessageBox.Show("Abra ou separe um projeto antes de adiciona-lo a playlist.",
                "StemMix", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (projectIsDirty && !SaveProjectState(showSuccess: false))
        {
            return;
        }

        try
        {
            AddPlaylistProject(projectService.GetProjectFilePath(currentProjectDirectory));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or
                                   ArgumentException or NotSupportedException or InvalidOperationException or
                                   System.Text.Json.JsonException)
        {
            ShowError("Nao foi possivel adicionar o projeto a playlist.", ex);
        }
    }

    private void AddProjectsToPlaylist_Click(object? sender, EventArgs e)
    {
        try
        {
            Directory.CreateDirectory(projectService.WorkspacePath);
            using var dialog = new OpenFileDialog
            {
                Filter = "Projeto StemMix|project.json",
                InitialDirectory = projectService.WorkspacePath,
                Multiselect = true,
                Title = "Adicionar projetos a playlist"
            };

            if (dialog.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            foreach (var projectFile in dialog.FileNames)
            {
                AddPlaylistProject(projectFile);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or
                                   ArgumentException or NotSupportedException or InvalidOperationException or
                                   System.Text.Json.JsonException)
        {
            ShowError("Nao foi possivel adicionar um ou mais projetos a playlist.", ex);
        }
    }

    private void RemovePlaylistItem_Click(object? sender, EventArgs e)
    {
        var index = playlistListBox.SelectedIndex;
        if (index < 0)
        {
            return;
        }

        playlistListBox.Items.RemoveAt(index);
        MarkPlaylistDirty();
        if (playlistListBox.Items.Count > 0)
        {
            playlistListBox.SelectedIndex = Math.Min(index, playlistListBox.Items.Count - 1);
        }

        UpdatePlaylistControlState();
    }

    private void SavePlaylist_Click(object? sender, EventArgs e)
    {
        SavePlaylistState(forcePrompt: false);
    }

    private void SavePlaylistAs_Click(object? sender, EventArgs e)
    {
        SavePlaylistState(forcePrompt: true);
    }

    private bool SavePlaylistState(bool forcePrompt = false)
    {
        try
        {
            var items = playlistListBox.Items.Cast<ProjectPlaylistItem>().ToList();
            var name = forcePrompt ? null : currentPlaylistName;
            if (string.IsNullOrWhiteSpace(name))
            {
                using var dialog = new SaveFileDialog
                {
                    Filter = "Playlist StemMix (*.playlist.json)|*.playlist.json",
                    Title = "Salvar playlist como",
                    FileName = currentPlaylistName ?? "Nova playlist"
                };
                if (dialog.ShowDialog() != DialogResult.OK)
                {
                    return false;
                }
                name = Path.GetFileNameWithoutExtension(dialog.FileName);
            }
            if (playlistService.GetPlaylistNames().Contains(name, StringComparer.OrdinalIgnoreCase) &&
                !string.Equals(currentPlaylistName, name, StringComparison.OrdinalIgnoreCase))
            {
                var answer = MessageBox.Show(
                    $"A playlist '{name}' ja existe. Deseja substitui-la?",
                    "StemMix",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (answer != DialogResult.Yes)
                {
                    return false;
                }
            }

            playlistService.Save(name, items);
            currentPlaylistName = name;
            playlistIsDirty = false;
            RefreshSavedPlaylists(name);
            RememberOpenedPlaylist(name);
            statusLabel.Text = "Playlist salva";
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or
                                   ArgumentException or System.Text.Json.JsonException)
        {
            ShowError("Nao foi possivel salvar a playlist.", ex);
            return false;
        }
    }

    private void LoadPlaylist_Click(object? sender, EventArgs e)
    {
        if (savedPlaylistsComboBox.SelectedItem is not string playlistName)
        {
            return;
        }

        LoadPlaylistByName(playlistName, confirmChanges: true);
    }

    private bool LoadPlaylistByName(string playlistName, bool confirmChanges)
    {
        if (confirmChanges && !ConfirmPlaylistChanges())
        {
            return false;
        }

        try
        {
            var playlist = playlistService.Load(playlistName);
            var unavailableDurations = 0;
            foreach (var item in playlist.Items)
            {
                if (item.Duration.HasValue)
                {
                    continue;
                }

                try
                {
                    item.Duration = GetPlaylistProjectDuration(item.ProjectFile);
                }
                catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or
                                           ArgumentException or InvalidOperationException or
                                           System.Text.Json.JsonException or NotSupportedException)
                {
                    unavailableDurations++;
                }
            }

            playlistListBox.Items.Clear();
            foreach (var item in playlist.Items)
            {
                playlistListBox.Items.Add(item);
            }

            updatingPlaylistUi = true;
            currentPlaylistName = playlist.Name;
            updatingPlaylistUi = false;
            if (playlistListBox.Items.Count > 0)
            {
                playlistListBox.SelectedIndex = 0;
            }

            statusLabel.Text = $"Playlist carregada: {playlist.Name}";
            currentPlaylistName = playlist.Name;
            playlistIsDirty = false;
            savedPlaylistsComboBox.SelectedItem = playlist.Name;
            RememberOpenedPlaylist(playlist.Name);
            if (unavailableDurations > 0)
            {
                MessageBox.Show(
                    $"A duracao nao esta disponivel para {unavailableDurations} faixa(s) da playlist.",
                    "StemMix",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            UpdatePlaylistControlState();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or
                                   ArgumentException or System.Text.Json.JsonException)
        {
            ShowError("Nao foi possivel abrir a playlist.", ex);
            return false;
        }
    }

    private void RestoreLastOpenedPlaylist()
    {
        try
        {
            var name = playlistService.GetLastOpenedPlaylistName();
            if (!string.IsNullOrWhiteSpace(name) &&
                playlistService.GetPlaylistNames().Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                LoadPlaylistByName(name, confirmChanges: false);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or
                                   ArgumentException or System.Text.Json.JsonException)
        {
            ShowError("Nao foi possivel reabrir a ultima playlist.", ex);
        }
    }

    private void RememberOpenedPlaylist(string name)
    {
        try
        {
            playlistService.SaveLastOpenedPlaylistName(name);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            ShowError("A playlist foi aberta, mas nao foi possivel salvar a preferencia de reabertura.", ex);
        }
    }

    private void PlaylistListBox_SelectedIndexChanged(object? sender, EventArgs e) =>
        UpdatePlaylistControlState();

    private void PlaylistNameTextBox_TextChanged(object? sender, EventArgs e)
    {
        if (!updatingPlaylistUi &&
            (playlistListBox.Items.Count > 0 || currentPlaylistName is not null) && 
            !string.Equals("", currentPlaylistName, StringComparison.Ordinal))
        {
            MarkPlaylistDirty();
        }
    }

    private void PlaylistListBox_DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= playlistListBox.Items.Count)
        {
            e.DrawBackground();
            return;
        }

        var item = (ProjectPlaylistItem)playlistListBox.Items[e.Index]!;
        var selected = (e.State & DrawItemState.Selected) != 0;
        var backgroundColor = selected
            ? Color.FromArgb(47, 64, 87)
            : e.Index % 2 == 0
                ? Color.FromArgb(12, 12, 12)
                : Color.FromArgb(18, 18, 18);
        var foregroundColor = selected
            ? Color.FromArgb(235, 242, 255)
            : Color.FromArgb(184, 211, 245);
        using (var background = new SolidBrush(backgroundColor))
        {
            e.Graphics.FillRectangle(background, e.Bounds);
        }

        var numberBounds = new Rectangle(e.Bounds.X + 12, e.Bounds.Y, 42, e.Bounds.Height);
        var durationBounds = new Rectangle(e.Bounds.Right - 92, e.Bounds.Y, 78, e.Bounds.Height);
        var titleBounds = new Rectangle(
            numberBounds.Right + 8,
            e.Bounds.Y,
            Math.Max(0, durationBounds.Left - numberBounds.Right - 18),
            e.Bounds.Height);
        TextRenderer.DrawText(e.Graphics, (e.Index + 1).ToString(), playlistListBox.Font,
            numberBounds, Color.FromArgb(0, 255, 0),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(e.Graphics, item.ProjectName, playlistListBox.Font,
            titleBounds, foregroundColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(e.Graphics, item.Duration is TimeSpan duration
                ? FormatTime(duration)
                : "--:--",
            playlistListBox.Font, durationBounds, Color.FromArgb(130, 165, 210),
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        e.DrawFocusRectangle();
    }

    private async void PlaylistListBox_DoubleClick(object? sender, EventArgs e)
    {
        await PlaySelectedPlaylistItemAsync();
    }

    private void PlaylistListBox_MouseDown(object? sender, MouseEventArgs e)
    {
        playlistDragIndex = e.Button == MouseButtons.Left
            ? playlistListBox.IndexFromPoint(e.Location)
            : -1;
        playlistDragStart = e.Location;
        if (playlistDragIndex >= 0)
        {
            playlistListBox.SelectedIndex = playlistDragIndex;
        }
    }

    private void PlaylistListBox_MouseMove(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || playlistDragIndex < 0)
        {
            return;
        }

        var dragSize = SystemInformation.DragSize;
        var dragBounds = new Rectangle(
            playlistDragStart.X - dragSize.Width / 2,
            playlistDragStart.Y - dragSize.Height / 2,
            dragSize.Width,
            dragSize.Height);
        if (dragBounds.Contains(e.Location))
        {
            return;
        }

        var sourceIndex = playlistDragIndex;
        playlistDragIndex = -1;
        playlistListBox.DoDragDrop(sourceIndex, DragDropEffects.Move);
    }

    private void PlaylistListBox_DragOver(object? sender, DragEventArgs e)
    {
        e.Effect = e.Data?.GetDataPresent(typeof(int)) == true
            ? DragDropEffects.Move
            : DragDropEffects.None;
    }

    private void PlaylistListBox_DragDrop(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetData(typeof(int)) is not int sourceIndex ||
            sourceIndex < 0 || sourceIndex >= playlistListBox.Items.Count)
        {
            return;
        }

        var targetIndex = playlistListBox.IndexFromPoint(playlistListBox.PointToClient(new Point(e.X, e.Y)));
        if (targetIndex < 0)
        {
            targetIndex = playlistListBox.Items.Count - 1;
        }
        if (targetIndex == sourceIndex)
        {
            return;
        }

        var item = playlistListBox.Items[sourceIndex];
        playlistListBox.Items.RemoveAt(sourceIndex);
        targetIndex = Math.Clamp(targetIndex, 0, playlistListBox.Items.Count);
        playlistListBox.Items.Insert(targetIndex, item);
        playlistListBox.SelectedIndex = targetIndex;
        MarkPlaylistDirty();
    }

    private TimeSpan GetPlaylistProjectDuration(string projectFile)
    {
        var fullProjectFile = Path.GetFullPath(projectFile);
        var projectDirectory = Path.GetDirectoryName(fullProjectFile)
            ?? throw new InvalidDataException("A pasta do projeto da playlist nao foi encontrada.");
        var savedProject = projectService.ReadProject(fullProjectFile);
        var sourcePath = projectService.ResolveProjectFile(projectDirectory, savedProject.SourceFile);
        using var reader = new NAudio.Wave.AudioFileReader(sourcePath);
        return reader.TotalTime;
    }

    private void RefreshSavedPlaylists(string? selectedName = null)
    {
        try
        {
            var playlists = playlistService.GetPlaylistNames();
            savedPlaylistsComboBox.Items.Clear();
            foreach (var name in playlists)
            {
                savedPlaylistsComboBox.Items.Add(name);
            }

            var selection = selectedName is null ? -1 : savedPlaylistsComboBox.Items.IndexOf(selectedName);
            if (selection < 0 && savedPlaylistsComboBox.Items.Count > 0)
            {
                selection = 0;
            }

            savedPlaylistsComboBox.SelectedIndex = selection;
            UpdatePlaylistControlState();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or
                                   System.Text.Json.JsonException)
        {
            savedPlaylistsComboBox.Items.Clear();
            statusLabel.Text = "Nao foi possivel ler as playlists";
            UpdatePlaylistControlState();
            ShowError("Nao foi possivel listar as playlists salvas.", ex);
        }
    }

    private ContextMenuStrip? playlistContextMenu;
    private void EnsurePlaylistContextMenu()
    {
        if (playlistContextMenu is not null) return;
        if (playlistListBox is null) return;
        playlistContextMenu = new ContextMenuStrip();
        var up = new ToolStripMenuItem("Subir");
        var down = new ToolStripMenuItem("Descer");
        var remove = new ToolStripMenuItem("Remover");
        var rename = new ToolStripMenuItem("Renomear");
        up.Click += (_, _) => MovePlaylistItem(-1);
        down.Click += (_, _) => MovePlaylistItem(1);
        remove.Click += (_, _) => RemovePlaylistItem_Click(null, EventArgs.Empty);
        rename.Click += (_, _) => RenamePlaylistItem_Click(null, EventArgs.Empty);
        playlistContextMenu.Items.AddRange(new ToolStripItem[] { up, down, remove, rename });
        playlistListBox.ContextMenuStrip = playlistContextMenu;
    }

    private void MovePlaylistItem(int direction)
    {
        var index = playlistListBox.SelectedIndex;
        if (index < 0) return;
        var newIndex = index + direction;
        if (newIndex < 0 || newIndex >= playlistListBox.Items.Count) return;
        var item = playlistListBox.Items[index];
        playlistListBox.Items.RemoveAt(index);
        playlistListBox.Items.Insert(newIndex, item);
        playlistListBox.SelectedIndex = newIndex;
        MarkPlaylistDirty();
    }

    private void RenamePlaylistItem_Click(object? sender, EventArgs e)
    {
        var index = playlistListBox.SelectedIndex;
        if (index < 0) return;
        var item = (ProjectPlaylistItem)playlistListBox.Items[index]!;
        using var dialog = new Form
        {
            Text = "Renomear projeto",
            Width = 360,
            Height = 140,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent
        };
        var textBox = new TextBox { Left = 12, Top = 12, Width = 320, Text = item.ProjectName };
        var ok = new Button { Text = "OK", Left = 172, Top = 48, Width = 75, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancelar", Left = 257, Top = 48, Width = 75, DialogResult = DialogResult.Cancel };
        dialog.Controls.Add(textBox);
        dialog.Controls.Add(ok);
        dialog.Controls.Add(cancel);
        dialog.AcceptButton = ok;
        dialog.CancelButton = cancel;
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var newName = textBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(newName)) return;
        item.ProjectName = newName;
        // Renomeia o projeto salvo (pasta + project.json)
        try
        {
            var projectDir = Path.GetDirectoryName(item.ProjectFile);
            var parentDir = projectDir is null ? null : Path.GetDirectoryName(projectDir);
            if (projectDir is not null && parentDir is not null)
            {
                var newDir = Path.Combine(parentDir, newName);
                if (!string.Equals(projectDir, newDir, StringComparison.OrdinalIgnoreCase) && !Directory.Exists(newDir))
                {
                    var oldProjectFile = item.ProjectFile;
                    var project = projectService.ReadProject(oldProjectFile);
                    project.ProjectName = newName;
                    Directory.Move(projectDir, newDir);
                    var newProjectFile = Path.Combine(newDir, Path.GetFileName(oldProjectFile));
                    item.ProjectFile = newProjectFile;
                    var json = System.Text.Json.JsonSerializer.Serialize(project, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
                    File.WriteAllText(newProjectFile, json);
                }
            }
        }
        catch { }
        playlistListBox.Invalidate();
        MarkPlaylistDirty();
    }
    private void UpdatePlaylistControlState()
    {
        EnsurePlaylistContextMenu();
        if (playlistListBox is null)
        {
            return;
        }

        var hasItems = playlistListBox.Items.Count > 0;
        playlistEmptyState.Visible = !hasItems;
        playButton.Enabled = !isSeparating && (hasItems || mixer is not null);
        pauseButton.Enabled = !isSeparating && mixer is not null;
        stopButton.Enabled = !isSeparating && mixer is not null;
        previousButton.Enabled = !isSeparating && (hasItems || mixer is not null);
        nextButton.Enabled = !isSeparating && hasItems;
        removePlaylistItemButton.Enabled = playlistListBox.SelectedIndex >= 0;
        loadPlaylistButton.Enabled = savedPlaylistsComboBox.SelectedIndex >= 0;
        addProjectsButton.Enabled = currentProjectDirectory is not null;
        previousButton.ForeColor = previousButton.Enabled ? Color.White : Color.FromArgb(110, 123, 141);
        nextButton.ForeColor = hasItems ? Color.White : Color.FromArgb(110, 123, 141);
    }

    private void AddPlaylistProject(string projectFile)
    {
        var fullProjectFile = Path.GetFullPath(projectFile);
        var savedProject = projectService.ReadProject(fullProjectFile);
        if (playlistListBox.Items.Cast<ProjectPlaylistItem>().Any(item =>
                string.Equals(item.ProjectFile, fullProjectFile, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        playlistListBox.Items.Add(new ProjectPlaylistItem
        {
            ProjectFile = fullProjectFile,
            ProjectName = savedProject.ProjectName,
            Duration = GetPlaylistProjectDuration(fullProjectFile)
        });
        MarkPlaylistDirty();
        if (playlistListBox.SelectedIndex < 0)
        {
            playlistListBox.SelectedIndex = playlistListBox.Items.Count - 1;
        }

        UpdatePlaylistControlState();
    }

    private bool ConfirmPlaylistChanges()
    {
        if (!playlistIsDirty)
        {
            return true;
        }

        var answer = MessageBox.Show(
            "A playlist tem alteracoes ainda nao salvas. Salvar agora?",
            "StemMix",
            MessageBoxButtons.YesNoCancel,
            MessageBoxIcon.Question);
        if (answer == DialogResult.Cancel)
        {
            return false;
        }

        return answer != DialogResult.Yes || SavePlaylistState();
    }

    private void MarkPlaylistDirty()
    {
        playlistIsDirty = true;
        if (currentPlaylistName is not null)
        {
            SavePlaylistState();
            return;
        }
        statusLabel.Text = "Playlist alterada (nao salva)";
    }

    private async Task PlayAdjacentPlaylistItemAsync(int direction, bool requireConfirmation = true)
    {
        var nextIndex = StemMix.Controllers.PlaylistNavigation.GetAdjacentIndex(
            playlistListBox.SelectedIndex,
            playlistListBox.Items.Count,
            direction);
        if (nextIndex < 0)
        {
            return;
        }

        await LoadAndPlayPlaylistItemAsync(nextIndex, requireConfirmation);
    }

    private async Task PlaySelectedPlaylistItemAsync()
    {
        var index = StemMix.Controllers.PlaylistNavigation.GetInitialIndex(
            playlistListBox.SelectedIndex,
            playlistListBox.Items.Count);
        if (index < 0)
        {
            return;
        }

        var item = (ProjectPlaylistItem)playlistListBox.Items[index]!;
        if (mixer is null || !IsPlaylistProjectLoaded(item))
        {
            await LoadAndPlayPlaylistItemAsync(index, requireConfirmation: true);
            return;
        }

        mixer.Play();
        wasPlaybackActive = true;
        UpdatePlaybackButtons();
    }

    private async Task LoadAndPlayPlaylistItemAsync(int index, bool requireConfirmation)
    {
        if (index < 0 || index >= playlistListBox.Items.Count)
        {
            return;
        }

        if (requireConfirmation && !ConfirmSaveChanges())
        {
            return;
        }

        if (!requireConfirmation && projectIsDirty && !SaveProjectState(showSuccess: false))
        {
            return;
        }

        var entry = (ProjectPlaylistItem)playlistListBox.Items[index]!;
        wasPlaybackActive = false;
        playlistListBox.SelectedIndex = index;
        if (!await OpenProjectFileAsync(entry.ProjectFile))
        {
            return;
        }

        mixer?.Play();
        wasPlaybackActive = mixer is not null;
        UpdatePlaybackButtons();
    }

    private bool IsPlaylistProjectLoaded(ProjectPlaylistItem item) =>
        currentProjectDirectory is not null &&
        string.Equals(
            Path.GetFullPath(projectService.GetProjectFilePath(currentProjectDirectory)),
            Path.GetFullPath(item.ProjectFile),
            StringComparison.OrdinalIgnoreCase);
}
