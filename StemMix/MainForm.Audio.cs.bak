using StemMix.Models;
using StemMix.Services;
using StemMix.Utils;

namespace StemMix;

public partial class MainForm
{
    private async void CreateProjectMenu_Click(object? sender, EventArgs e)
    {
        if (!ConfirmSaveChanges() || !ConfirmPlaylistChanges())
        {
            return;
        }

        using var dialog = new OpenFileDialog
        {
            Filter = "Arquivos de audio|*.mp3;*.wav",
            Title = "Importar MP3 - escolher audio"
        };

        if (dialog.ShowDialog() != DialogResult.OK)
        {
            return;
        }

        await ImportAudioAsync(dialog.FileName);
        await SeparateAudioAsync();
    }

    private async void ImportYouTubeMenu_Click(object? sender, EventArgs e)
    {
        if (!ConfirmSaveChanges() || !ConfirmPlaylistChanges())
        {
            return;
        }

        using var dialog = new YouTubeImportDialog();
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var url = dialog.Url;
        if (string.IsNullOrWhiteSpace(url))
        {
            MessageBox.Show("Informe a URL do vídeo do YouTube.", "StemMix",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!ToolAvailable("yt-dlp"))
        {
            ShowError("O yt-dlp não está instalado. Instale-o e adicione ao PATH para importar do YouTube.", new Exception());
            return;
        }

        if (!ToolAvailable("ffmpeg"))
        {
            ShowError("O ffmpeg não está instalado. Instale-o e adicione ao PATH para converter o áudio.", new Exception());
            return;
        }

        var tempMp3 = await DownloadYouTubeAudioAsync(url, dialog.Quality);
        if (tempMp3 is null)
        {
            return;
        }

        try
        {
            await ImportAudioAsync(tempMp3);
            await SeparateAudioAsync();

            var addPlaylist = MessageBox.Show("Adicionar o projeto a playlist aberta?", "StemMix",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (addPlaylist == DialogResult.Yes)
            {
                if (string.IsNullOrWhiteSpace(currentPlaylistName))
                {
                    currentPlaylistName = "Nova playlist";
                }
                try
                {
                    AddPlaylistProject(projectService.GetProjectFilePath(currentProjectDirectory!));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or
                                           ArgumentException or NotSupportedException or InvalidOperationException or
                                           System.Text.Json.JsonException)
                {
                    ShowError("Nao foi possivel adicionar o projeto a playlist.", ex);
                }
            }
        }
        finally
        {
            try
            {
                if (File.Exists(tempMp3)) File.Delete(tempMp3);
            }
            catch { }
        }
    }

    private static bool ToolAvailable(string toolName)
    {
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = toolName,
                Arguments = "--version",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var process = System.Diagnostics.Process.Start(psi);
            return process is not null && process.WaitForExit(5000);
        }
        catch
        {
            return false;
        }
    }

    private async Task<string?> GetYouTubeTitleAsync(string url)
    {
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "yt-dlp",
                Arguments = $"--get-title \"{url}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var process = System.Diagnostics.Process.Start(psi);
            if (process is null) return null;
            var title = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();
            title = title.Trim();
            return string.IsNullOrWhiteSpace(title) ? null : title;
        }
        catch { return null; }
    }

    private static string SanitizeFileName(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c, '_');
        }
        name = System.Text.RegularExpressions.Regex.Replace(name, @"[^\w\s\-]", "");
        name = name.Trim();
        if (name.Length > 60) name = name.Substring(0, 60).TrimEnd();
        if (string.IsNullOrWhiteSpace(name)) name = "YouTube";
        return name;
    }

    private async Task<string?> DownloadYouTubeAudioAsync(string url, string quality)
    {
        var title = await GetYouTubeTitleAsync(url);
        var safeName = SanitizeFileName(title ?? "YouTube");
        var baseName = $"StemMix_YouTube_{safeName}_{Guid.NewGuid():N}".Substring(0, Math.Min(120, $"StemMix_YouTube_{safeName}_{Guid.NewGuid():N}".Length));
        var tempFile = Path.Combine(Path.GetTempPath(), $"{baseName}.mp3");
        var tempOutput = Path.Combine(Path.GetTempPath(), $"{baseName}.%(ext)s");

        var qualityArg = quality switch
        {
            "320 kbps" => "--audio-quality 0",
            "256 kbps" => "--audio-quality 1",
            "192 kbps" => "--audio-quality 2",
            "128 kbps" => "--audio-quality 3",
            _ => "--audio-quality 0"
        };

        var psi = new System.Diagnostics.ProcessStartInfo
        {
            FileName = "yt-dlp",
            Arguments = $"-x --audio-format mp3 {qualityArg} --output \"{tempOutput}\" \"{url}\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        var downloadCancellation = new CancellationTokenSource();

        SetSeparating(true);
        statusLabel.Text = "Baixando áudio do YouTube...";
        progressLabel.Text = "Aguardando yt-dlp...";
        progressBar.Style = ProgressBarStyle.Marquee;

        try
        {
            using var process = System.Diagnostics.Process.Start(psi);
            if (process is null)
            {
                ShowError("Não foi possível iniciar o yt-dlp.", new Exception());
                return null;
            }

            var error = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync(downloadCancellation.Token);

            if (process.ExitCode != 0)
            {
                ShowError($"Falha ao baixar o áudio do YouTube.{Environment.NewLine}{error}", new Exception());
                return null;
            }

            if (!File.Exists(tempFile))
            {
                var candidates = Directory.GetFiles(Path.GetTempPath(), "StemMix_YouTube_*.mp3");
                if (candidates.Length > 0)
                {
                    tempFile = candidates[0];
                }
                else
                {
                    ShowError("O arquivo MP3 não foi gerado pelo yt-dlp.", new Exception());
                    return null;
                }
            }

            return tempFile;
        }
        catch (OperationCanceledException)
        {
            statusLabel.Text = "Download cancelado";
            return null;
        }
        catch (Exception ex)
        {
            ShowError("Erro ao baixar o áudio do YouTube.", ex);
            return null;
        }
        finally
        {
            downloadCancellation.Dispose();
            SetSeparating(false);
            progressBar.Style = ProgressBarStyle.Continuous;
        }
    }

    private async Task ImportAudioAsync(string sourcePath)
    {
        controller.ImportAudio(sourcePath);
        fileLabel.Text = Path.GetFileName(inputPath);
        statusLabel.Text = "Audio importado";
        progressLabel.Text = "Pronto para separar";
        progressBar.Value = 0;
        ClearStemControls();
        SetProjectControlsEnabled(false);
        globalEqualizerControl.SetState(0, new float[10], true);
        waveformPreview.Clear();
        await LoadWaveformPreviewAsync(sourcePath);
        progressLabel.Text = "Pronto para separar";
    }

    private async Task SeparateAudioAsync()
    {
        if (string.IsNullOrEmpty(inputPath))
        {
            MessageBox.Show("Importe um arquivo MP3 ou WAV primeiro.", "StemMix",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            var savedProject = projectService.FindProjectForAudio(inputPath);
            if (savedProject is not null)
            {
                if (currentProjectDirectory is null ||
                    !string.Equals(
                        Path.GetFullPath(currentProjectDirectory),
                        Path.GetFullPath(Path.GetDirectoryName(savedProject)!),
                        StringComparison.OrdinalIgnoreCase))
                {
                    if (ConfirmSaveChanges())
                    {
                        await OpenProjectFileAsync(savedProject);
                    }
                }
                else
                {
                    statusLabel.Text = "Projeto ja separado";
                    progressLabel.Text = "As faixas salvas ja estao prontas para mixagem.";
                }

                return;
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            ShowError("Nao foi possivel verificar projetos existentes.", ex);
            return;
        }

        separationCancellation?.Dispose();
        separationCancellation = new CancellationTokenSource();
        SetSeparating(true);

        IProgress<string> progress = new Progress<string>(message =>
        {
            progressLabel.Text = message;
            statusLabel.Text = "Separando";
        });

        try
        {
            var workspaceProject = projectService.PrepareForSeparation(inputPath);
            currentProjectDirectory = workspaceProject.DirectoryPath;
            inputPath = workspaceProject.SourcePath;

            var outputDirectory = Path.Combine(workspaceProject.DirectoryPath, "stems");
            var cachedStems = await cache.TryGetAsync(workspaceProject.SourcePath);
            if (cachedStems is not null)
            {
                progress.Report("Importando faixas ja separadas para o workspace...");
                var targetDirectory = Path.Combine(
                    outputDirectory,
                    "htdemucs_6s",
                    Path.GetFileNameWithoutExtension(workspaceProject.SourcePath));
                Directory.CreateDirectory(targetDirectory);
                stems = cachedStems.Select(cachedStem =>
                {
                    var targetPath = Path.Combine(targetDirectory, $"{cachedStem.Name}.wav");
                    if (!string.Equals(
                            Path.GetFullPath(cachedStem.FilePath),
                            Path.GetFullPath(targetPath),
                            StringComparison.OrdinalIgnoreCase))
                    {
                        File.Copy(cachedStem.FilePath, targetPath, true);
                    }

                    return new StemTrack(cachedStem.Name, targetPath);
                }).ToList();
            }
            else
            {
                var service = new DemucsService(
                    string.IsNullOrWhiteSpace(demucsExecutablePath) ? null : demucsExecutablePath);
                stems = await service.SeparateAsync(
                    workspaceProject.SourcePath,
                    outputDirectory,
                    progress,
                    separationCancellation.Token);
            }

            controller.PrepareSeparatedProject(stems, currentProjectDirectory, inputPath);
            var mixer = controller.Mixer
                ?? throw new InvalidOperationException("Nao foi possivel iniciar a mixagem das faixas separadas.");
            mixer.PreampGainDb = globalEqualizerControl.PreampGainDb;
            mixer.SetEqualizerGains(globalEqualizerControl.GainsDb);
            mixer.EqualizerEnabled = globalEqualizerControl.IsEnabled;
            BuildStemControls();
            if (!controller.SaveCurrentProject())
            {
                throw new InvalidOperationException("Nao foi possivel salvar o projeto separado.");
            }
            statusLabel.Text = "Separado e salvo";
            progressBar.Style = ProgressBarStyle.Continuous;
            progressBar.Value = 100;
            progressLabel.Text = $"Projeto salvo em {currentProjectDirectory}";
            SetProjectControlsEnabled(true);
            RefreshRecentProjects();
        }
        catch (OperationCanceledException)
        {
            statusLabel.Text = "Separacao cancelada";
            progressLabel.Text = "Cancelado";
        }
        catch (Exception ex)
        {
            statusLabel.Text = "Erro";
            progressLabel.Text = ex.Message;
            ShowError("Nao foi possivel separar o audio.", ex);
        }
        finally
        {
            SetSeparating(false);
        }
    }

    private void CancelButton_Click(object? sender, EventArgs e)
    {
        separationCancellation?.Cancel();
    }

    private void ExportButton_Click(object? sender, EventArgs e)
    {
        if (stems is null || inputPath is null)
        {
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "WAV|*.wav",
            Title = "Exportar mixagem",
            FileName = $"{Path.GetFileNameWithoutExtension(inputPath)} - mix.wav"
        };

        if (dialog.ShowDialog() != DialogResult.OK)
        {
            return;
        }

        try
        {
            mixer?.Stop();
            AudioExporter.Export(
                stems,
                dialog.FileName,
                mixer?.MasterVolume ?? 1.0f,
                mixer?.PreampGainDb ?? 0.0f,
                mixer?.EqualizerGainsDb ?? new float[10],
                mixer?.EqualizerEnabled ?? true);
            statusLabel.Text = "Mix exportado";
            progressLabel.Text = dialog.FileName;
        }
        catch (Exception ex)
        {
            ShowError("Nao foi possivel exportar a mixagem.", ex);
        }
    }

    private async Task LoadWaveformPreviewAsync(string path)
    {
        waveformLoadCancellation?.Cancel();
        waveformLoadCancellation?.Dispose();
        waveformLoadCancellation = new CancellationTokenSource();
        var token = waveformLoadCancellation.Token;
        progressLabel.Text = "Gerando preview da forma de onda...";
        try
        {
            await waveformPreview.LoadWaveformAsync(path, token);
            progressLabel.Text = "Preview pronto";
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            progressLabel.Text = "Preview de forma de onda indisponivel";
            ShowError("Nao foi possivel gerar o preview de audio.", ex);
        }
    }
}
