using NAudio.Dsp;
using NAudio.Wave;

namespace StemMix.Services;

public sealed class GlobalEqualizerSampleProvider : ISampleProvider
{
    private static readonly float[] BandFrequencies =
        { 60, 170, 310, 600, 1000, 3000, 6000, 12000, 14000, 16000 };

    private readonly ISampleProvider source;
    private readonly object sync = new();
    private readonly float[] gainsDb = new float[BandFrequencies.Length];
    private BiQuadFilter[][] filters;
    private float preampGainDb;
    private float preampGain = 1.0f;
    private bool enabled = true;

    public GlobalEqualizerSampleProvider(ISampleProvider source)
    {
        this.source = source;
        filters = Array.Empty<BiQuadFilter[]>();
        RebuildFilters();
    }

    public WaveFormat WaveFormat => source.WaveFormat;

    public float PreampGainDb
    {
        get { lock (sync) return preampGainDb; }
        set
        {
            lock (sync)
            {
                preampGainDb = Math.Clamp(value, -12.0f, 12.0f);
                preampGain = (float)Math.Pow(10, preampGainDb / 20.0);
            }
        }
    }

    public bool Enabled
    {
        get { lock (sync) return enabled; }
        set { lock (sync) enabled = value; }
    }

    public float[] GetGains()
    {
        lock (sync)
        {
            return (float[])gainsDb.Clone();
        }
    }

    public void SetGains(IReadOnlyList<float> gains)
    {
        if (gains.Count != gainsDb.Length)
        {
            throw new ArgumentException($"O EQ requer {gainsDb.Length} bandas.", nameof(gains));
        }

        lock (sync)
        {
            for (var index = 0; index < gainsDb.Length; index++)
            {
                gainsDb[index] = Math.Clamp(gains[index], -12.0f, 12.0f);
            }

            RebuildFilters();
        }
    }

    public int Read(float[] buffer, int offset, int count)
    {
        var read = source.Read(buffer, offset, count);
        lock (sync)
        {
            if (!enabled)
            {
                return read;
            }

            var channelCount = WaveFormat.Channels;
            for (var sample = 0; sample < read; sample++)
            {
                var channelFilters = filters[(offset + sample) % channelCount];
                var index = offset + sample;
                var value = buffer[index];
                foreach (var filter in channelFilters)
                {
                    value = filter.Transform(value);
                }

                buffer[index] = value * preampGain;
            }
        }

        return read;
    }

    private void RebuildFilters()
    {
        var sampleRate = WaveFormat.SampleRate;
        filters = new BiQuadFilter[WaveFormat.Channels][];
        for (var channel = 0; channel < filters.Length; channel++)
        {
            filters[channel] = BandFrequencies.Select((frequency, index) =>
                BiQuadFilter.PeakingEQ(sampleRate, frequency, 1.0f, gainsDb[index])).ToArray();
        }
    }
}
