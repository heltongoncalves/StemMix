using System.Diagnostics;
using StemMix.Services;

namespace StemMix;

public sealed class StartupSplashForm : Form
{
    private readonly AppSettingsService settingsService = new();
    private readonly Label demucsStatus = CreateStatusLabel("Demucs: verificando...");
    private readonly Label pythonStatus = CreateStatusLabel("Python e pacotes: aguardando");
    private readonly Label cudaStatus = CreateStatusLabel("GPU/CUDA: aguardando");
    private readonly Label ytdlpStatus = CreateStatusLabel("yt-dlp: aguardando");
    private readonly Label ffmpegStatus = CreateStatusLabel("ffmpeg: aguardando");
    private readonly Button continueButton = new();

    public StartupSplashForm()
    {
        BackColor = Color.FromArgb(15, 20, 29);
        ForeColor = Color.FromArgb(231, 237, 247);
        Font = new Font("Segoe UI", 9F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(520, 385);
        Text = "Inicializando StemMix";

        var title = new Label
        {
            Text = "StemMix",
            Dock = DockStyle.Top,
            Height = 58,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 23F, FontStyle.Bold),
            ForeColor = Color.FromArgb(243, 246, 252)
        };
        var subtitle = new Label
        {
            Text = "Verificando componentes de audio e aceleracao local",
            Dock = DockStyle.Top,
            Height = 32,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.FromArgb(150, 164, 184)
        };
        var         checks = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 186,
            FlowDirection = FlowDirection.TopDown,
            Padding = new Padding(65, 14, 10, 0),
            WrapContents = false
        };
        checks.Controls.Add(demucsStatus);
        checks.Controls.Add(pythonStatus);
        checks.Controls.Add(cudaStatus);
        checks.Controls.Add(ytdlpStatus);
        checks.Controls.Add(ffmpegStatus);

        continueButton.Text = "Continuar";
        continueButton.Size = new Size(150, 42);
        continueButton.FlatStyle = FlatStyle.Flat;
        continueButton.FlatAppearance.BorderSize = 0;
        continueButton.BackColor = Color.FromArgb(45, 122, 105);
        continueButton.ForeColor = Color.White;
        continueButton.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        continueButton.Anchor = AnchorStyles.Bottom;
        continueButton.Location = new Point((ClientSize.Width - continueButton.Width) / 2, 323);
        continueButton.Visible = false;
        continueButton.Click += (_, _) => Close();

        Controls.Add(continueButton);
        Controls.Add(checks);
        Controls.Add(subtitle);
        Controls.Add(title);
        Shown += StartupSplashForm_Shown;
        WinampChildWindows.Frame(this);
    }

    private async void StartupSplashForm_Shown(object? sender, EventArgs e)
    {
        var minimumDisplay = Task.Delay(TimeSpan.FromSeconds(0.8));
        var failures = new List<string>();
        string demucsPath;

        try
        {
            demucsPath = settingsService.GetDemucsExecutablePath();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            SetStatus(demucsStatus, $"Configuracao: falha ({ex.Message})", false);
            SetStatus(pythonStatus, "Python e pacotes: nao verificados", false);
            SetStatus(cudaStatus, "GPU/CUDA: nao verificada", false);
            continueButton.Visible = true;
            await minimumDisplay;
            return;
        }

        if (!File.Exists(demucsPath))
        {
            SetStatus(demucsStatus, "Demucs: nao encontrado. Configure em Configuracoes.", false);
            SetStatus(pythonStatus, "Python e pacotes: nao verificados", false);
            SetStatus(cudaStatus, "GPU/CUDA: nao verificada", false);
            SetStatus(ytdlpStatus, "yt-dlp: nao verificado", false);
            SetStatus(ffmpegStatus, "ffmpeg: nao verificado", false);
            failures.Add("Demucs nao encontrado.");
        }
        else
        {
            SetStatus(demucsStatus, "Demucs: encontrado", true);
            var environmentDirectory = Directory.GetParent(Path.GetDirectoryName(demucsPath)!)?.FullName;
            var pythonPath = environmentDirectory is null
                ? null
                : Path.Combine(environmentDirectory, "python.exe");
            if (pythonPath is null || !File.Exists(pythonPath))
            {
                SetStatus(pythonStatus, "Python do ambiente Demucs: nao encontrado", false);
                SetStatus(cudaStatus, "GPU/CUDA: nao verificada", false);
                SetStatus(ytdlpStatus, "yt-dlp: nao verificado", false);
                SetStatus(ffmpegStatus, "ffmpeg: nao verificado", false);
                failures.Add("Python do ambiente nao encontrado.");
            }
            else
            {
                SetStatus(pythonStatus, "Python, Demucs e PyTorch: verificando...", null);
                SetStatus(cudaStatus, "GPU/CUDA: verificando...", null);
                try
                {
                    var result = await CheckPythonEnvironmentAsync(pythonPath);
                    SetStatus(pythonStatus, result.ExitCode == 0
                        ? "Python, Demucs e PyTorch: prontos"
                        : "Python/Demucs/PyTorch: falha ao importar", result.ExitCode == 0);
                    var hasCuda = result.ExitCode == 0 &&
                                  result.Output.Contains("CUDA=True", StringComparison.OrdinalIgnoreCase);
                    SetStatus(cudaStatus, hasCuda
                        ? "GPU/CUDA: disponivel"
                        : "GPU/CUDA: indisponivel; confira o driver e o PyTorch CUDA", hasCuda);
                    if (result.ExitCode != 0)
                    {
                        failures.Add($"Falha ao validar Python: {result.Output}");
                    }
                    else if (!hasCuda)
                    {
                        failures.Add("A aceleracao CUDA nao esta disponivel.");
                    }
                }
                catch (Exception ex) when (ex is IOException or InvalidOperationException or
                                           OperationCanceledException or System.ComponentModel.Win32Exception)
                {
                    SetStatus(pythonStatus, $"Python/Demucs/PyTorch: falha ({ex.Message})", false);
                    SetStatus(cudaStatus, "GPU/CUDA: nao verificada", false);
                    failures.Add(ex.Message);
                }
            }
        }

        SetStatus(ytdlpStatus, ToolAvailable("yt-dlp")
            ? "yt-dlp: encontrado"
            : "yt-dlp: nao encontrado (opcional para YouTube)", true);
        SetStatus(ffmpegStatus, ToolAvailable("ffmpeg")
            ? "ffmpeg: encontrado"
            : "ffmpeg: nao encontrado (opcional para YouTube)", true);

        await minimumDisplay;
        if (failures.Count == 0)
        {
            Close();
            return;
        }

        continueButton.Text = "Continuar mesmo assim";
        continueButton.Visible = true;
        Activate();
    }

    private static async Task<(int ExitCode, string Output)> CheckPythonEnvironmentAsync(string pythonPath)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = pythonPath,
            Arguments = "-c \"import torch, demucs, torchaudio; print('CUDA=' + str(torch.cuda.is_available()))\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        using var process = new Process { StartInfo = startInfo };
        process.Start();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var stdoutTask = process.StandardOutput.ReadToEndAsync(timeout.Token);
        var stderrTask = process.StandardError.ReadToEndAsync(timeout.Token);
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
            throw;
        }

        var output = await stdoutTask;
        var error = await stderrTask;
        return (process.ExitCode, string.IsNullOrWhiteSpace(error) ? output : $"{output} {error}");
    }

    private static Label CreateStatusLabel(string text) => new()
    {
        Text = text,
        Width = 390,
        Height = 30,
        TextAlign = ContentAlignment.MiddleLeft,
        ForeColor = Color.FromArgb(175, 188, 207),
        Font = new Font("Segoe UI", 9F)
    };

    private static void SetStatus(Label label, string text, bool? success)
    {
        label.Text = text;
        label.ForeColor = success switch
        {
            true => Color.FromArgb(111, 209, 164),
            false => Color.FromArgb(238, 132, 132),
            _ => Color.FromArgb(235, 199, 110)
        };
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
}
