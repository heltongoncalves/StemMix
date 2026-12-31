using System.Diagnostics;
using StemMix.Models;

namespace StemMix.Services;

public sealed class DemucsService
{
    private readonly string demucsPath;

    public DemucsService(string? demucsPath = null)
    {
        this.demucsPath = demucsPath ?? FindDemucs();
    }

    public string ExecutablePath => demucsPath;

    public async Task<IReadOnlyList<StemTrack>> SeparateAsync(
        string inputPath,
        string outputDirectory,
        IProgress<string> progress,
        CancellationToken cancellationToken)
    {
        if (!File.Exists(demucsPath))
        {
            throw new FileNotFoundException(
                $"Demucs não foi encontrado em '{demucsPath}'. Configure o ambiente em Configurações.",
                demucsPath);
        }

        Directory.CreateDirectory(outputDirectory);
        progress.Report("Iniciando Demucs...");

        var startInfo = new ProcessStartInfo
        {
            FileName = demucsPath,
            Arguments = $"-n htdemucs_6s --filename {{stem}}.{{ext}} -d cuda --mp3 --mp3-bitrate 320 -o \"{outputDirectory}\" \"{inputPath}\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        using var process = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        process.Start();

        var stdout = ReadLinesAsync(process.StandardOutput, progress, cancellationToken);
        var stderr = ReadLinesAsync(process.StandardError, progress, cancellationToken);
        await Task.WhenAll(stdout, stderr);
        await process.WaitForExitAsync(cancellationToken);

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"Demucs terminou com codigo {process.ExitCode}. Verifique CUDA, FFmpeg e o caminho do ambiente.");
        }

        progress.Report("Localizando stems...");
        var stemDirectory = FindStemDirectory(outputDirectory, inputPath);
        if (stemDirectory is null)
        {
            throw new DirectoryNotFoundException(
                $"Nao foi encontrada a pasta de stems em '{outputDirectory}'.");
        }

        var names = new[] { "vocals", "drums", "bass", "guitar", "piano", "other" };
        var stems = new List<StemTrack>();
        foreach (var name in names)
        {
            var path = Path.Combine(stemDirectory, $"{name}.mp3");
            if (!File.Exists(path))
            {
                throw new FileNotFoundException($"Stem esperado nao encontrado: {name}.mp3", path);
            }

            stems.Add(new StemTrack(name, path));
        }

        progress.Report("Separacao concluida.");
        return stems;
    }

    private static async Task ReadLinesAsync(
        StreamReader reader,
        IProgress<string> progress,
        CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync();
            if (line is null)
            {
                break;
            }

            if (!string.IsNullOrWhiteSpace(line))
            {
                progress.Report(line.Trim());
            }
        }
    }

    private static string? FindStemDirectory(string outputDirectory, string inputPath)
    {
        var inputName = Path.GetFileNameWithoutExtension(inputPath);
        var direct = Path.Combine(outputDirectory, "htdemucs_6s");
        if (Directory.Exists(direct))
        {
            return direct;
        }

        return Directory.EnumerateDirectories(outputDirectory, "*", SearchOption.AllDirectories)
            .FirstOrDefault(directory =>
                names.All(name => File.Exists(Path.Combine(directory, $"{name}.mp3"))) &&
                directory.EndsWith(inputName, StringComparison.OrdinalIgnoreCase));
    }

    private static readonly string[] names = { "vocals", "drums", "bass", "guitar", "piano", "other" };

    private static string FindDemucs()
    {
        var candidates = new[]
        {
            Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\miniforge3\envs\demucs-env\Scripts\demucs.exe"),
            Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\anaconda3\envs\demucs-env\Scripts\demucs.exe"),
            Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\miniconda3\envs\demucs-env\Scripts\demucs.exe"),
            "demucs.exe"
        };

        return candidates.FirstOrDefault(File.Exists) ?? candidates[0];
    }
}
