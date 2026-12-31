using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using StemMix.Models;

namespace StemMix.Services;

public sealed class StemMixerService : IDisposable
{
    private readonly IReadOnlyList<StemTrack> stems;
    private readonly MixingSampleProvider mixer;
    private readonly GlobalEqualizerSampleProvider equalizer;
    private readonly VolumeSampleProvider masterVolume;
    private readonly MeteringSampleProvider masterMeter;
    private readonly WaveOutEvent output = new();
    private float masterPeakLevel;
    private bool isDisposed;

    public StemMixerService(IReadOnlyList<StemTrack> stems)
    {
        this.stems = stems;
        mixer = new MixingSampleProvider(WaveFormat.CreateIeeeFloatWaveFormat(44100, 2))
        {
            ReadFully = true
        };
        equalizer = new GlobalEqualizerSampleProvider(mixer);
        masterVolume = new VolumeSampleProvider(equalizer);
        masterMeter = new MeteringSampleProvider(masterVolume);
        masterMeter.StreamVolume += (_, args) =>
        {
            MasterPeakLevel = args.MaxSampleValues.Max();
        };

        foreach (var stem in stems)
        {
            var reader = new AudioFileReader(stem.FilePath);
            var volume = new VolumeSampleProvider(reader.ToSampleProvider());
            var meter = new MeteringSampleProvider(volume);
            meter.StreamVolume += (_, args) =>
            {
                stem.PeakLevel = args.MaxSampleValues.Max();
            };
            stem.Reader = reader;
            stem.VolumeProvider = volume;
            mixer.AddMixerInput(meter);
        }

        ApplyMix();
        output.Init(masterMeter);
    }

    public PlaybackState PlaybackState => output.PlaybackState;
    public TimeSpan CurrentTime => stems.FirstOrDefault()?.Reader?.CurrentTime ?? TimeSpan.Zero;
    public TimeSpan Duration => stems.FirstOrDefault()?.Reader?.TotalTime ?? TimeSpan.Zero;
    public float MasterPeakLevel
    {
        get => Volatile.Read(ref masterPeakLevel);
        private set => Volatile.Write(ref masterPeakLevel, Math.Clamp(value, 0.0f, 1.5f));
    }
    public float MasterVolume
    {
        get => masterVolume.Volume;
        set => masterVolume.Volume = Math.Clamp(value, 0.0f, 2.0f);
    }
    public float PreampGainDb
    {
        get => equalizer.PreampGainDb;
        set => equalizer.PreampGainDb = value;
    }
    public bool EqualizerEnabled
    {
        get => equalizer.Enabled;
        set => equalizer.Enabled = value;
    }
    public float[] EqualizerGainsDb => equalizer.GetGains();

    public void SetEqualizerGains(IReadOnlyList<float> gains) => equalizer.SetGains(gains);

    public void ApplyMix()
    {
        var hasSolo = stems.Any(stem => stem.IsSolo);
        foreach (var stem in stems)
        {
            if (stem.VolumeProvider is null)
            {
                continue;
            }

            var effective = stem.IsMuted || (hasSolo && !stem.IsSolo) ? 0.0f : stem.Volume;
            stem.VolumeProvider.Volume = effective;
        }
    }

    public void Play()
    {
        if (output.PlaybackState != PlaybackState.Playing)
        {
            if (output.PlaybackState == PlaybackState.Stopped &&
                stems.All(stem => stem.Reader is not null &&
                                  stem.Reader.Position >= stem.Reader.Length))
            {
                ResetPositions();
            }

            output.Play();
        }
    }

    public void Pause()
    {
        if (output.PlaybackState == PlaybackState.Playing)
        {
            output.Pause();
        }
    }

    public void Stop()
    {
        output.Stop();
        ResetPositions();
    }

    public void Seek(TimeSpan position)
    {
        var duration = Duration;
        var target = position < TimeSpan.Zero
            ? TimeSpan.Zero
            : position > duration ? duration : position;
        var wasPlaying = output.PlaybackState == PlaybackState.Playing;
        output.Stop();
        foreach (var stem in stems)
        {
            if (stem.Reader is not null)
            {
                var readerTarget = target > stem.Reader.TotalTime ? stem.Reader.TotalTime : target;
                stem.Reader.CurrentTime = readerTarget;
            }
        }

        if (wasPlaying)
        {
            output.Play();
        }
    }

    private void ResetPositions()
    {
        foreach (var stem in stems)
        {
            if (stem.Reader is not null)
            {
                stem.Reader.Position = 0;
            }
        }
    }

    public void Export(string outputPath)
    {
        foreach (var stem in stems)
        {
            if (stem.Reader is not null)
            {
                stem.Reader.Position = 0;
            }
        }

        ApplyMix();
        using var writer = new WaveFileWriter(outputPath, masterMeter.WaveFormat);
        var buffer = new float[masterMeter.WaveFormat.Channels * 4096];
        while (true)
        {
            var read = masterMeter.Read(buffer, 0, buffer.Length);
            if (read == 0)
            {
                break;
            }

            writer.WriteSamples(buffer, 0, read);
        }
    }

    public void Dispose()
    {
        if (isDisposed)
        {
            return;
        }

        output.Stop();
        output.Dispose();
        foreach (var stem in stems)
        {
            stem.Reader?.Dispose();
        }
        isDisposed = true;
    }
}
