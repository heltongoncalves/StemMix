using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Text.Json;
using NAudio.Midi;
using NAudio.Wave;
using StemMix.Controls;

namespace StemMix;

public partial class MainForm
{
    private sealed record TabNote(double Start, double Length, int Midi);

    private sealed class TabData
    {
        public string Stem { get; set; } = "";
        public double Bpm { get; set; } = 120;
        public double Offset { get; set; }
        public int BeatsPerBar { get; set; } = 4;
        public int View { get; set; } = 2;
        public List<TabNote> Notes { get; set; } = new();
    }

    private sealed class TabMidi : IDisposable
    {
        private readonly System.Diagnostics.Stopwatch clock = new();
        private List<(double Time, bool On, int Midi)> events = new();
        private MidiOut? output;
        private double start;
        private int next;

        public bool Playing => clock.IsRunning;
        public double Time => start + clock.Elapsed.TotalSeconds;

        public void Play(IEnumerable<TabNote> notes, int program, double from)
        {
            Stop();
            if (MidiOut.NumberOfDevices == 0) throw new InvalidOperationException("Nenhum dispositivo MIDI encontrado.");
            output ??= new MidiOut(0);
            output.Send(MidiMessage.ChangePatch(program, 1).RawData);

            var list = notes.ToList();
            if (!list.Any(n => n.Start + n.Length > from)) from = 0;
            events = list.Where(n => n.Start + n.Length > from)
                .SelectMany(n => new[]
                {
                    (Time: Math.Max(n.Start, from), On: true, n.Midi),
                    (Time: n.Start + n.Length, On: false, n.Midi)
                })
                .OrderBy(x => x.Time).ThenBy(x => x.On)
                .ToList();
            start = from;
            next = 0;
            clock.Restart();
        }

        public void Tick()
        {
            if (!Playing || output is null) return;
            while (next < events.Count && events[next].Time <= Time)
            {
                var item = events[next++];
                output.Send(item.On
                    ? MidiMessage.StartNote(item.Midi, 100, 1).RawData
                    : MidiMessage.StopNote(item.Midi, 0, 1).RawData);
            }
            if (next >= events.Count) Stop();
        }

        public void Stop()
        {
            if (!Playing) return;
            clock.Reset();
            output?.Reset();
        }

        public void Dispose()
        {
            Stop();
            output?.Dispose();
            output = null;
        }
    }

    // Timbres General MIDI (base 0)
    private static int TabProgram(string stem)
    {
        var key = stem.ToLowerInvariant();
        if (key.Contains("bass") || key.Contains("baixo")) return 33;
        if (key.Contains("vocal") || key.Contains("voz")) return 52;
        if (key.Contains("guitar")) return 27;
        return 0; // piano
    }

    // Liga o recurso sem alterar os arquivos existentes
    [ModuleInitializer]
    internal static void InitTablature() => Application.Idle += TabScan;

    private static void TabScan(object? sender, EventArgs e)
    {
        var form = Application.OpenForms.OfType<MainForm>().FirstOrDefault();
        form?.TabAttachMenus(form.mixerLayout);
    }

    private Form? tabWindow;
    private TabSheet? tabSheet;
    private bool tabBusy;

    private void TabAttachMenus(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            if (child is MixerChannelControl { IsMaster: false, ContextMenuStrip: null } channel)
            {
                var menu = new ContextMenuStrip();
                menu.Items.Add("Extrair tabulatura/partitura", null, async (_, _) => await TabOpen(channel.ChannelName, false));
                menu.Items.Add("Extrair novamente", null, async (_, _) => await TabOpen(channel.ChannelName, true));
                channel.ContextMenuStrip = menu;
            }
            TabAttachMenus(child);
        }
    }

    private async Task TabOpen(string channelName, bool force)
    {
        var stem = stems?.FirstOrDefault(s => CultureName(s.Name) == channelName);
        var project = currentProjectDirectory;
        if (stem is null || tabBusy) return;
        if (project is null)
        {
            MessageBox.Show("Salve o projeto antes de extrair.", "StemMix");
            return;
        }
        var key = stem.Name.ToLowerInvariant();
        if (key.Contains("drum") || key.Contains("bateria"))
        {
            MessageBox.Show("Bateria nao tem notas para tablatura.", "StemMix");
            return;
        }

        var bass = key.Contains("bass") || key.Contains("baixo");
        var mono = bass || key.Contains("vocal") || key.Contains("voz");
        var file = Path.Combine(project, "tabs", key + ".json");
        tabBusy = true;
        var previous = statusLabel.Text;
        try
        {
            TabData? data = null;
            if (!force && File.Exists(file))
                data = JsonSerializer.Deserialize<TabData>(await File.ReadAllTextAsync(file));
            if (data is null)
            {
                statusLabel.Text = "Extraindo notas...";
                UseWaitCursor = true;
                var path = stem.FilePath;
                data = await Task.Run(() => TabExtract(path, bass, mono));
                data.Stem = stem.Name;
                if (File.Exists(file))
                    data.View = JsonSerializer.Deserialize<TabData>(await File.ReadAllTextAsync(file))?.View ?? 2;
                TabSave(file, data);
            }
            if (currentProjectDirectory == project) TabShow(data, file, project, bass, channelName);
        }
        catch (Exception ex)
        {
            ShowError("Nao foi possivel extrair a tabulatura.", ex);
        }
        finally
        {
            tabBusy = false;
            UseWaitCursor = false;
            statusLabel.Text = previous;
        }
    }

    private static void TabSave(string file, TabData data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, JsonSerializer.Serialize(data));
    }

    private static TabData TabExtract(string path, bool bass, bool mono)
    {
        const int size = 4096, hop = 512, rate = 11025;
        var samples = new List<float>(new float[size / 2]);
        using (var reader = new AudioFileReader(path))
        {
            var channels = reader.WaveFormat.Channels;
            var step = reader.WaveFormat.SampleRate / (double)rate;
            var buffer = new float[reader.WaveFormat.SampleRate * channels];
            double next = step, sum = 0;
            int read, count = 0, index = 0;
            while ((read = reader.Read(buffer, 0, buffer.Length)) > 0)
                for (var i = 0; i + channels <= read; i += channels)
                {
                    for (var c = 0; c < channels; c++) sum += buffer[i + c] / channels;
                    count++;
                    if (++index < next) continue;
                    samples.Add((float)(sum / count));
                    sum = 0; count = 0; next += step;
                }
        }

        int low = bass ? 28 : 40, high = bass ? 60 : 84, voices = mono ? 1 : 4;
        var frames = new List<Dictionary<int, float>>();
        var fft = new NAudio.Dsp.Complex[size];
        var mags = new float[size / 2];
        for (var start = 0; start + size <= samples.Count; start += hop)
        {
            for (var i = 0; i < size; i++)
            {
                fft[i].X = (float)(samples[start + i] * NAudio.Dsp.FastFourierTransform.HannWindow(i, size));
                fft[i].Y = 0;
            }
            NAudio.Dsp.FastFourierTransform.FFT(true, 12, fft);
            for (var i = 0; i < mags.Length; i++) mags[i] = MathF.Sqrt(fft[i].X * fft[i].X + fft[i].Y * fft[i].Y);

            var found = new Dictionary<int, float>();
            var first = 0f;
            for (var v = 0; v < voices; v++)
            {
                int best = 0; var score = 0f;
                for (var midi = low; midi <= high; midi++)
                {
                    var f = 440 * Math.Pow(2, (midi - 69) / 12.0);
                    var fundamental = Peak(f);
                    var total = fundamental;
                    for (var h = 2; h <= 5; h++) total += Peak(f * h) / h;
                    if (fundamental > total * 0.15f && total > score) { score = total; best = midi; }
                }
                if (best == 0 || (v > 0 && score < first * 0.4f)) break;
                if (v == 0) first = score;
                found[best] = score;
                var freq = 440 * Math.Pow(2, (best - 69) / 12.0);
                for (var h = 1; h <= 6; h++)
                {
                    var bin = (int)Math.Round(freq * h * size / rate);
                    for (var b = bin - 2; b <= bin + 2; b++)
                        if (b >= 0 && b < mags.Length) mags[b] = 0;
                }
            }
            frames.Add(found);

            float Peak(double f)
            {
                var from = Math.Max(1, (int)(f * 0.98 * size / rate));
                var to = Math.Min(mags.Length - 1, (int)Math.Ceiling(f * 1.02 * size / rate));
                var max = 0f;
                for (var b = from; b <= to; b++) max = Math.Max(max, mags[b]);
                return max;
            }
        }

        var all = frames.SelectMany(f => f.Values).OrderBy(x => x).ToList();
        var floor = all.Count == 0 ? 0 : all[(int)(all.Count * 0.98)] * 0.1f;
        var data = new TabData();
        var onsets = new float[frames.Count];
        for (var midi = low; midi <= high; midi++)
        {
            var begin = -1; var last = -1; var level = 0f;
            for (var i = 0; i <= frames.Count; i++)
            {
                var value = i < frames.Count ? frames[i].GetValueOrDefault(midi) : 0;
                var on = value > floor;
                var attack = on && begin >= 0 && i - begin > 3 && value > level * 1.7f;
                if (begin >= 0 && (attack || i == frames.Count || (!on && i - last > 1)))
                {
                    if (last - begin >= 1)
                    {
                        data.Notes.Add(new TabNote(begin * (double)hop / rate, (last - begin + 1) * (double)hop / rate, midi));
                        onsets[begin] += 1;
                    }
                    begin = -1;
                }
                if (!on) continue;
                if (begin < 0) begin = i;
                last = i; level = value;
            }
        }
        data.Notes = data.Notes.OrderBy(n => n.Start).ToList();

        // Andamento aproximado por autocorrelacao dos ataques
        double bestScore = 0;
        for (var bpm = 60; bpm <= 180; bpm++)
        {
            var lag = 60.0 * rate / hop / bpm;
            double score = 0;
            for (var i = 0; i + lag + 1 < onsets.Length; i++)
            {
                var j = i + (int)lag;
                var frac = lag - (int)lag;
                score += onsets[i] * (onsets[j] * (1 - frac) + onsets[j + 1] * frac);
            }
            score *= Math.Exp(-Math.Pow(Math.Log2(bpm / 120.0), 2));
            if (score > bestScore) { bestScore = score; data.Bpm = bpm; }
        }
        data.Offset = data.Notes.FirstOrDefault()?.Start ?? 0;
        return data;
    }

    private void TabShow(TabData data, string file, string project, bool bass, string name)
    {
        tabWindow?.Dispose();
        // A pauta comeca no inicio da musica, mantendo o alinhamento dos compassos
        // (tambem corrige extracoes ja salvas)
        if (data.Bpm > 0 && data.BeatsPerBar > 0)
            data.Offset %= 60.0 / data.Bpm * data.BeatsPerBar;
        var window = CreateSkinWindow("StemMix Partitura",
            new Size(LogicalToDeviceUnits(900), LogicalToDeviceUnits(520)), true);
        tabWindow = window;

        var sheet = new TabSheet(data, bass) { Dock = DockStyle.Fill };
        tabSheet = sheet;
        var midi = new TabMidi();
        void PlayMidi(double from)
        {
            try { midi.Play(data.Notes, TabProgram(data.Stem), from); }
            catch (Exception ex) { ShowError("Nao foi possivel tocar o MIDI.", ex); }
        }
        sheet.Seek = seconds =>
        {
            mixer?.Seek(TimeSpan.FromSeconds(Math.Max(0, seconds)));
            UpdatePlaybackPosition();
            if (midi.Playing) PlayMidi(Math.Max(0, seconds));
        };

        var bar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top, Height = LogicalToDeviceUnits(32),
            BackColor = Color.FromArgb(35, 35, 35), ForeColor = Color.Gainsboro
        };
        Label Caption(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(8, 7, 2, 0) };
        var view = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = LogicalToDeviceUnits(110) };
        view.Items.AddRange(new object[] { "Tablatura", "Partitura", "Ambas" });
        view.SelectedIndex = Math.Clamp(data.View, 0, 2);
        sheet.View = view.SelectedIndex;
        var bpm = new NumericUpDown { Minimum = 30, Maximum = 300, DecimalPlaces = 1, Value = (decimal)Math.Clamp(data.Bpm, 30, 300), Width = LogicalToDeviceUnits(70) };
        var beats = new NumericUpDown { Minimum = 2, Maximum = 7, Value = Math.Clamp(data.BeatsPerBar, 2, 7), Width = LogicalToDeviceUnits(45) };
        var offset = new NumericUpDown { Minimum = 0, Maximum = 3600, DecimalPlaces = 2, Increment = 0.05m, Value = (decimal)Math.Clamp(data.Offset, 0, 3600), Width = LogicalToDeviceUnits(70) };
        void Changed(object? s, EventArgs e)
        {
            data.Bpm = (double)bpm.Value;
            data.BeatsPerBar = (int)beats.Value;
            data.Offset = (double)offset.Value;
            sheet.Reflow();
            try { TabSave(file, data); }
            catch (IOException ex) { ShowError("Nao foi possivel salvar.", ex); }
        }
        view.SelectedIndexChanged += (s, e) =>
        {
            data.View = sheet.View = view.SelectedIndex;
            Changed(s, e);
        };
        Button Transport(string text) => new()
        {
            Text = text, AutoSize = true, FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(58, 58, 58), ForeColor = Color.Gainsboro,
            Margin = new Padding(8, 3, 0, 0)
        };
        var play = Transport("▶ MIDI");
        var stop = Transport("■ Stop");
        play.Click += (_, _) => PlayMidi(mixer?.CurrentTime.TotalSeconds ?? 0);
        stop.Click += (_, _) => midi.Stop();
        bpm.ValueChanged += Changed;
        beats.ValueChanged += Changed;
        offset.ValueChanged += Changed;
        bar.Controls.AddRange(new Control[]
        {
            Caption(name), view, Caption("BPM"), bpm, Caption("Tempos"), beats, Caption("Inicio (s)"), offset, play, stop
        });

        window.Controls.Add(sheet);
        window.Controls.Add(bar);

        var timer = new System.Windows.Forms.Timer { Interval = 15 };
        timer.Tick += (_, _) =>
        {
            if (currentProjectDirectory != project) { midi.Stop(); window.Hide(); return; }
            if (!window.Visible) { midi.Stop(); return; }
            midi.Tick();
            if (midi.Playing) sheet.Sync(midi.Time, true);
            else sheet.Sync(mixer?.CurrentTime.TotalSeconds ?? 0, mixer?.PlaybackState == PlaybackState.Playing);
        };
        window.Disposed += (_, _) => { timer.Dispose(); midi.Dispose(); };
        timer.Start();

        window.Location = new Point(Left + 40, Top + 80);
        window.Show();
        // Mesma barra de titulo e encaixe das janelas EQ e STEMS
        typeof(WinampChildWindows).GetMethod("Skin",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
            ?.Invoke(null, new object[] { window });
        sheet.Reflow();
    }

    private sealed class TabSheet : System.Windows.Forms.Panel
    {
        private const int Left0 = 45, Space = 10, BarsPerRow = 4;
        private readonly TabData data;
        private readonly bool bass;
        private double time;
        private int currentRow = -1;
        public int View = 2;
        public Action<double>? Seek;

        public TabSheet(TabData data, bool bass)
        {
            this.data = data;
            this.bass = bass;
            DoubleBuffered = true;
            ResizeRedraw = true;
            AutoScroll = true;
            BackColor = Color.White;
        }

        private double BarSeconds => 60.0 / data.Bpm * data.BeatsPerBar;
        private int Strings => bass ? 4 : 6;
        private int ScoreHeight => View == 0 ? 0 : 110;
        private int RowHeight => ScoreHeight + (View == 1 ? 20 : 100);
        private float BarWidth => Math.Max(120, (ClientSize.Width - Left0 - 10) / (float)BarsPerRow);
        private int Bars => Math.Max(1, (int)Math.Ceiling(
            ((data.Notes.Count == 0 ? 0 : data.Notes.Max(n => n.Start + n.Length)) - data.Offset) / BarSeconds));
        private int Rows => (Bars + BarsPerRow - 1) / BarsPerRow;

        public void Reflow()
        {
            AutoScrollMinSize = new Size((int)(Left0 + BarWidth * BarsPerRow), Rows * RowHeight + 20);
            currentRow = -1;
            Invalidate();
        }

        public void Sync(double seconds, bool playing)
        {
            if (currentRow >= 0 && Math.Abs(seconds - time) < 0.001) return;
            time = seconds;
            var row = (int)(Math.Max(0, time - data.Offset) / BarSeconds) / BarsPerRow;
            // Ao abrir (currentRow < 0), posiciona mesmo com a musica pausada
            if ((playing || currentRow < 0) && row != currentRow)
            {
                currentRow = row;
                AutoScrollPosition = new Point(0, row * RowHeight);
            }
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            var x = e.X - AutoScrollPosition.X - Left0;
            var row = (e.Y - AutoScrollPosition.Y) / RowHeight;
            // Clique no aviso (topo de uma linha vazia) pula para a proxima nota
            var from = data.Offset + row * BarsPerRow * BarSeconds;
            var next = data.Notes.FirstOrDefault(n => n.Start + n.Length > from);
            if ((e.Y - AutoScrollPosition.Y) % RowHeight < 18 && next is not null &&
                next.Start >= from + BarsPerRow * BarSeconds)
            {
                Seek?.Invoke(next.Start);
                return;
            }
            if (x >= 0) Seek?.Invoke(data.Offset + (row * BarsPerRow + Math.Min(x / BarWidth, BarsPerRow)) * BarSeconds);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(AutoScrollPosition.X, AutoScrollPosition.Y);
            using var small = new Font("Tahoma", 11, GraphicsUnit.Pixel);
            using var clef = new Font("Segoe UI Symbol", 40, GraphicsUnit.Pixel);
            using var line = new Pen(Color.Gray);
            using var cursor = new Pen(Color.FromArgb(230, 30, 30), 2);

            var slot = 60.0 / data.Bpm / 4; // semicolcheia
            var slotsPerBar = data.BeatsPerBar * 4;
            var groups = data.Notes
                .GroupBy(n => (int)Math.Round((n.Start - data.Offset) / slot))
                .Where(x => x.Key >= 0).OrderBy(x => x.Key);
            var width = BarWidth;

            for (var row = 0; row < Rows; row++)
            {
                var top = row * RowHeight;
                var right = Left0 + width * BarsPerRow;
                var staffBottom = top + 70;
                var tabTop = top + ScoreHeight + 20;
                g.DrawString((row * BarsPerRow + 1).ToString(), small, Brushes.Gray, 4, top + 2);
                if (View != 0)
                {
                    for (var i = 0; i < 5; i++) g.DrawLine(line, 8, staffBottom - i * Space, right, staffBottom - i * Space);
                    g.DrawString(bass ? "𝄢" : "𝄞", clef, Brushes.Black, 6, staffBottom - 48);
                }
                if (View != 1)
                {
                    for (var i = 0; i < Strings; i++) g.DrawLine(line, 8, tabTop + i * Space, right, tabTop + i * Space);
                    g.DrawString("T\nA\nB", small, Brushes.Black, 12, tabTop + 4);
                }
                for (var b = 0; b <= BarsPerRow; b++)
                {
                    var x = Left0 + b * width;
                    if (View != 0) g.DrawLine(line, x, staffBottom - 4 * Space, x, staffBottom);
                    if (View != 1) g.DrawLine(line, x, tabTop, x, tabTop + (Strings - 1) * Space);
                }
            }

            int[] open = bass ? new[] { 43, 38, 33, 28 } : new[] { 64, 59, 55, 50, 45, 40 };
            int[] steps = { 0, 0, 1, 1, 2, 3, 3, 4, 4, 5, 5, 6 };
            var position = 0;
            foreach (var group in groups)
            {
                var bar = group.Key / slotsPerBar;
                var row = bar / BarsPerRow;
                var x = Left0 + (bar % BarsPerRow) * width + 10 + (group.Key % slotsPerBar) * (width - 14) / slotsPerBar;
                var top = row * RowHeight;
                var notes = group.DistinctBy(n => n.Midi).OrderByDescending(n => n.Midi).ToList();

                if (View != 0)
                {
                    var bottom = top + 70;
                    var reference = bass ? 18 : 30;
                    var highest = (float)bottom;
                    var lowest = 0f;
                    var length = notes.Max(n => n.Length) / (slot * 4);
                    foreach (var note in notes)
                    {
                        var written = note.Midi + 12;
                        var pitch = written % 12;
                        var step = (written / 12 - 1) * 7 + steps[pitch] - reference;
                        var y = bottom - step * Space / 2f;
                        for (var s = 10; s <= step; s += 2) g.DrawLine(line, x - 4, bottom - s * Space / 2f, x + 11, bottom - s * Space / 2f);
                        for (var s = -2; s >= step; s -= 2) g.DrawLine(line, x - 4, bottom - s * Space / 2f, x + 11, bottom - s * Space / 2f);
                        if (pitch is 1 or 3 or 6 or 8 or 10) g.DrawString("♯", small, Brushes.Black, x - 11, y - 7);
                        if (length < 1.6) g.FillEllipse(Brushes.Black, x, y - 4, 8, 8);
                        else g.DrawEllipse(Pens.Black, x, y - 4, 8, 8);
                        highest = Math.Min(highest, y);
                        lowest = Math.Max(lowest, y);
                    }
                    g.DrawLine(Pens.Black, x + 8, lowest, x + 8, highest - 25);
                    if (length < 0.75) g.DrawLine(Pens.Black, x + 8, highest - 25, x + 14, highest - 17);
                    if (length < 0.35) g.DrawLine(Pens.Black, x + 8, highest - 20, x + 14, highest - 12);
                }

                if (View == 1) continue;
                var used = new HashSet<int>();
                foreach (var note in notes.AsEnumerable().Reverse())
                {
                    var choice = Enumerable.Range(0, open.Length)
                        .Where(s => !used.Contains(s) && note.Midi - open[s] is >= 0 and <= 19)
                        .OrderBy(s => note.Midi == open[s] ? 1 : Math.Abs(note.Midi - open[s] - position))
                        .Select(s => (int?)s).FirstOrDefault();
                    if (choice is not int index) continue;
                    used.Add(index);
                    var fret = note.Midi - open[index];
                    if (fret > 0) position = fret;
                    var y = top + ScoreHeight + 20 + index * Space;
                    g.FillRectangle(Brushes.White, x, y - 5, fret > 9 ? 13 : 8, 10);
                    g.DrawString(fret.ToString(), small, Brushes.Black, x - 2, y - 7);
                }
            }

            var played = Math.Max(0, time - data.Offset) / BarSeconds;
            var current = (int)played / BarsPerRow;
            var cx = Left0 + (float)(played - current * BarsPerRow) * width;
            g.DrawLine(cursor, cx, current * RowHeight + 10, cx, (current + 1) * RowHeight - 8);

            // Avisa quando a linha atual nao tem notas
            var from = data.Offset + current * BarsPerRow * BarSeconds;
            var next = data.Notes.FirstOrDefault(n => n.Start + n.Length > from);
            if (next is null || next.Start >= from + BarsPerRow * BarSeconds)
            {
                var message = next is null
                    ? "Sem notas até o fim da música"
                    : $"Sem notas neste trecho. Próxima em {TimeSpan.FromSeconds(next.Start):m\\:ss} (clique aqui para ir)";
                g.DrawString(message, small, Brushes.DarkRed, Left0 + 10, current * RowHeight + 2);
            }
        }
    }
}
