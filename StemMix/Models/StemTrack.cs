using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace StemMix.Models;

public sealed class StemTrack
{
    private float peakLevel;

    public StemTrack(string name, string filePath)
    {
        Name = name;
        FilePath = filePath;
    }

    public string Name { get; }
    public string FilePath { get; }
    public float Volume { get; set; } = 1.0f;
    public bool IsMuted { get; set; }
    public bool IsSolo { get; set; }
    public float PeakLevel
    {
        get => Volatile.Read(ref peakLevel);
        set => Volatile.Write(ref peakLevel, Math.Clamp(value, 0.0f, 1.5f));
    }
    public AudioFileReader? Reader { get; set; }
    public VolumeSampleProvider? VolumeProvider { get; set; }
}
