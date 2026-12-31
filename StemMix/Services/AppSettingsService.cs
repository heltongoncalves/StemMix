using System.Text.Json;
using StemMix.Models;

namespace StemMix.Services;

public sealed class AppSettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string settingsFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "StemMix",
        "settings.json");

    public string GetDemucsExecutablePath()
    {
        if (File.Exists(settingsFile))
        {
            using var stream = File.OpenRead(settingsFile);
            var settings = JsonSerializer.Deserialize<AppSettings>(stream)
                ?? throw new InvalidDataException("O arquivo de configuracoes do StemMix esta vazio.");
            return settings.DemucsExecutablePath;
        }

        var candidates = new[]
        {
            Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\miniforge3\envs\demucs-env\Scripts\demucs.exe"),
            Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\anaconda3\envs\demucs-env\Scripts\demucs.exe"),
            Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\miniconda3\envs\demucs-env\Scripts\demucs.exe")
        };
        return candidates.FirstOrDefault(File.Exists) ?? candidates[0];
    }

    public void SaveDemucsExecutablePath(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("O executavel selecionado nao foi encontrado.", path);
        }

        var directory = Path.GetDirectoryName(settingsFile)
            ?? throw new InvalidOperationException("A pasta de configuracoes do StemMix nao pode ser determinada.");
        Directory.CreateDirectory(directory);
        var temporaryFile = settingsFile + ".tmp";
        File.WriteAllText(temporaryFile, JsonSerializer.Serialize(
            new AppSettings { DemucsExecutablePath = Path.GetFullPath(path) },
            JsonOptions));
        File.Move(temporaryFile, settingsFile, true);
    }
}
