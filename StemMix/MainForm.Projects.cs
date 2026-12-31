namespace StemMix;

public partial class MainForm
{
    private void SaveProjectMenu_Click(object? sender, EventArgs e)
    {
        SaveProjectState(showSuccess: true);
    }

    private async void OpenProjectMenu_Click(object? sender, EventArgs e)
    {
        if (!ConfirmSaveChanges())
        {
            return;
        }

        Directory.CreateDirectory(projectService.WorkspacePath);
        using var dialog = new OpenFileDialog
        {
            Filter = "Projeto StemMix|project.json",
            InitialDirectory = projectService.WorkspacePath,
            Title = "Abrir projeto StemMix"
        };

        if (dialog.ShowDialog() == DialogResult.OK)
        {
            await OpenProjectFileAsync(dialog.FileName);
        }
    }

    private void DemucsPathMenu_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "Executavel Demucs|demucs.exe|Executaveis|*.exe",
            FileName = Path.GetFileName(demucsExecutablePath),
            InitialDirectory = Path.GetDirectoryName(demucsExecutablePath),
            Title = "Localizar demucs.exe"
        };

        if (dialog.ShowDialog() == DialogResult.OK)
        {
            try
            {
                appSettings.SaveDemucsExecutablePath(dialog.FileName);
                demucsExecutablePath = Path.GetFullPath(dialog.FileName);
                demucsPathMenu.ToolTipText = demucsExecutablePath;
                statusLabel.Text = "Caminho do Demucs salvo";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                ShowError("Nao foi possivel salvar o caminho do Demucs.", ex);
            }
        }
    }

    private async Task<bool> OpenProjectFileAsync(string projectFile)
    {
        try
        {
            var fullProjectFile = Path.GetFullPath(projectFile);
            controller.OpenProject(fullProjectFile);
            var savedProject = controller.LastOpenedProject!;
            var mixer = controller.Mixer!;
            globalEqualizerControl.SetState(mixer.PreampGainDb, mixer.EqualizerGainsDb, mixer.EqualizerEnabled);
            fileLabel.Text = savedProject.ProjectName;
            statusLabel.Text = "Projeto aberto";
            progressBar.Value = 100;
            BuildStemControls();
            SetProjectControlsEnabled(true);
            UpdatePlaybackPosition();
            await LoadWaveformPreviewAsync(controller.InputPath!);
            progressLabel.Text = controller.CurrentProjectDirectory;
            RefreshRecentProjects();
            UpdatePlaybackPosition();
            UpdatePlaybackButtons();
            UpdatePlaylistControlState();
            return true;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or
                                   ArgumentException or System.Text.Json.JsonException)
        {
            ShowError("Nao foi possivel abrir o projeto.", ex);
            return false;
        }
    }

    private void RefreshRecentProjects()
    {
        recentProjectsMenu.DropDownItems.Clear();
        IReadOnlyList<string> recent;
        try
        {
            recent = projectService.GetRecentProjects();
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            recentProjectsMenu.DropDownItems.Add(new ToolStripMenuItem("Falha ao ler a lista de projetos")
            {
                Enabled = false
            });
            statusLabel.Text = "Falha na lista de recentes";
            return;
        }

        if (recent.Count == 0)
        {
            recentProjectsMenu.DropDownItems.Add(new ToolStripMenuItem("Nenhum projeto recente")
            {
                Enabled = false
            });
            return;
        }

        foreach (var projectFile in recent.Take(20))
        {
            var projectName = Path.GetFileName(Path.GetDirectoryName(projectFile));
            var item = new ToolStripMenuItem(projectName)
            {
                ToolTipText = projectFile
            };
            item.Click += async (_, _) =>
            {
                if (ConfirmSaveChanges())
                {
                    await OpenProjectFileAsync(projectFile);
                }
            };
            recentProjectsMenu.DropDownItems.Add(item);
        }
    }

    private void AutosaveTimer_Tick(object? sender, EventArgs e)
    {
        autosaveTimer.Stop();
        SaveProjectState(showSuccess: false);
    }

    private bool SaveProjectState(bool showSuccess)
    {
        if (stems is null || inputPath is null || currentProjectDirectory is null)
        {
            if (showSuccess)
            {
                MessageBox.Show("Separe uma musica antes de salvar um projeto.", "StemMix",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            return false;
        }

        try
        {
            if (!controller.SaveCurrentProject())
            {
                return false;
            }
            statusLabel.Text = "Projeto salvo";
            RefreshRecentProjects();
            if (showSuccess)
            {
                MessageBox.Show(
                    $"Projeto salvo em:\n{currentProjectDirectory}",
                    "StemMix",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            statusLabel.Text = "Falha ao salvar";
            ShowError("Nao foi possivel salvar o projeto.", ex);
            return false;
        }
    }

    private bool ConfirmSaveChanges()
    {
        if (!projectIsDirty)
        {
            return true;
        }

        var answer = MessageBox.Show(
            "Este projeto tem alteracoes ainda nao salvas. Salvar agora?",
            "StemMix",
            MessageBoxButtons.YesNoCancel,
            MessageBoxIcon.Question);
        if (answer == DialogResult.Cancel)
        {
            return false;
        }

        return answer != DialogResult.Yes || SaveProjectState(showSuccess: false);
    }
}
