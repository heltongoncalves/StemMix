using StemMix.Models;

namespace StemMix.Utils;

public sealed class AudioExporter
{
    public static void Export(
        IReadOnlyList<StemTrack> stems,
        string outputPath,
        float masterVolume,
        float preampGainDb,
        IReadOnlyList<float> equalizerGainsDb,
        bool equalizerEnabled)
    {
        var exportStems = stems.Select(stem => new StemTrack(stem.Name, stem.FilePath)
        {
            Volume = stem.Volume,
            IsMuted = stem.IsMuted,
            IsSolo = stem.IsSolo
        }).ToList();
        using var mixer = new StemMix.Services.StemMixerService(exportStems);
        mixer.MasterVolume = masterVolume;
        mixer.PreampGainDb = preampGainDb;
        mixer.SetEqualizerGains(equalizerGainsDb);
        mixer.EqualizerEnabled = equalizerEnabled;
        mixer.Export(outputPath);
    }
}
