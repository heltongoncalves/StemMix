namespace StemMix.Models;

public sealed class SavedProject
{
    public string ProjectName { get; set; } = "";
    public string SourceFile { get; set; } = "";
    public string SourceHash { get; set; } = "";
    public float MasterVolume { get; set; } = 1.0f;
    public float PreampGainDb { get; set; }
    public bool EqualizerEnabled { get; set; } = true;
    public List<float> EqualizerGainsDb { get; set; } = new();
    public float LowGainDb { get; set; }
    public float MidGainDb { get; set; }
    public float HighGainDb { get; set; }
    public DateTime LastSavedUtc { get; set; } = DateTime.UtcNow;
    public DateTime LastOpenedUtc { get; set; } = DateTime.UtcNow;
    public List<SavedStem> Stems { get; set; } = new();

    public float[] GetEqualizerGains()
    {
        if (EqualizerGainsDb is { Count: 10 })
        {
            return EqualizerGainsDb.Select(gain => Math.Clamp(gain, -12.0f, 12.0f)).ToArray();
        }

        return new[]
        {
            LowGainDb, LowGainDb, LowGainDb,
            MidGainDb, MidGainDb, MidGainDb, MidGainDb,
            HighGainDb, HighGainDb, HighGainDb
        }.Select(gain => Math.Clamp(gain, -12.0f, 12.0f)).ToArray();
    }
}

public sealed class SavedStem
{
    public string Name { get; set; } = "";
    public string FilePath { get; set; } = "";
    public float Volume { get; set; } = 1.0f;
    public bool IsMuted { get; set; }
    public bool IsSolo { get; set; }
}

public sealed record WorkspaceProject(string Name, string DirectoryPath, string SourcePath);
