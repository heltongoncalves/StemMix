using NAudio.Dsp;
using NAudio.Wave;

namespace StemMix;

// Le os stems harmonicos em paralelo ao player, sem interferir no audio
internal sealed class ChordDetector : IDisposable
{
    private const int Order = 14;
    private const int Size = 1 << Order;
    private static readonly string[] Notes =
        { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };
    private static readonly (string Suffix, int[] Tones, double Weight)[] Shapes =
    {
        ("", new[] { 0, 4, 7 }, 1.0), ("m", new[] { 0, 3, 7 }, 1.0),
        ("7", new[] { 0, 4, 7, 10 }, 0.97), ("m7", new[] { 0, 3, 7, 10 }, 0.97),
        ("7M", new[] { 0, 4, 7, 11 }, 0.96)
    };

    private readonly Dictionary<string, AudioFileReader> readers = new();
    private readonly double[] smooth = new double[12];
    private readonly double[] bassSmooth = new double[12];
    private readonly object sync = new();

    public (string Chord, int Confidence) Analyze(
        IReadOnlyList<(string Path, bool IsBass)> stems, TimeSpan time)
    {
        lock (sync)
        {
            if (stems.Any(s => !readers.ContainsKey(s.Path))) Reset();

            var harmony = new double[12];
            var bass = new double[12];
            foreach (var (path, isBass) in stems)
            {
                if (!readers.TryGetValue(path, out var reader))
                    readers[path] = reader = new AudioFileReader(path);
                AddChroma(reader, time, isBass ? bass : harmony);
            }

            var bassMax = bass.Max();
            var total = harmony.Zip(bass, (h, b) => h + b * 0.5).ToArray();
            var max = total.Max();
            if (max < 0.5) return ("-", 0);

            for (var i = 0; i < 12; i++)
            {
                smooth[i] = smooth[i] * 0.4 + total[i] / max * 0.6;
                bassSmooth[i] = bassSmooth[i] * 0.4 + (bassMax > 0.5 ? bass[i] / bassMax : 0) * 0.6;
            }

            var norm = Math.Sqrt(smooth.Sum(v => v * v));
            double best = 0, fit = 0;
            var root = 0;
            var shape = Shapes[0];
            foreach (var candidate in Shapes)
                for (var r = 0; r < 12; r++)
                {
                    var similarity = candidate.Tones.Sum(t => smooth[(r + t) % 12])
                        / (norm * Math.Sqrt(candidate.Tones.Length));
                    var score = similarity * candidate.Weight + bassSmooth[r] * 0.12;
                    if (score <= best) continue;
                    (best, fit, root, shape) = (score, similarity, r, candidate);
                }

            var name = Notes[root] + shape.Suffix;
            var low = Array.IndexOf(bassSmooth, bassSmooth.Max());
            if (bassSmooth[low] > 0.5 && low != root && shape.Tones.Contains((low - root + 12) % 12))
                name += "/" + Notes[low];
            return (name, (int)Math.Round(Math.Clamp(fit, 0, 1) * 100));
        }
    }

    private static void AddChroma(AudioFileReader reader, TimeSpan time, double[] chroma)
    {
        if (time >= reader.TotalTime) return;
        reader.CurrentTime = time;
        var channels = reader.WaveFormat.Channels;
        var buffer = new float[Size * channels];
        var read = reader.Read(buffer, 0, buffer.Length) / channels;

        var fft = new Complex[Size];
        for (var i = 0; i < read; i++)
        {
            float sum = 0;
            for (var c = 0; c < channels; c++) sum += buffer[i * channels + c];
            fft[i].X = (float)(sum / channels * FastFourierTransform.HannWindow(i, Size));
        }
        FastFourierTransform.FFT(true, Order, fft);

        var hz = reader.WaveFormat.SampleRate / (double)Size;
        double Magnitude(int i) => Math.Sqrt(fft[i].X * fft[i].X + fft[i].Y * fft[i].Y);
        for (var i = (int)(55 / hz); i < (int)(2000 / hz); i++)
        {
            var m = Magnitude(i);
            // Somente picos; ignora ruido
            if (m < 0.001 || m < Magnitude(i - 1) || m < Magnitude(i + 1)) continue;
            var midi = (int)Math.Round(69 + 12 * Math.Log2(i * hz / 440));
            chroma[midi % 12] += m * 200;
        }
    }

    public void Reset()
    {
        lock (sync)
        {
            foreach (var reader in readers.Values) reader.Dispose();
            readers.Clear();
            Array.Clear(smooth);
            Array.Clear(bassSmooth);
        }
    }

    public void Dispose() => Reset();
}
