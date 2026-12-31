using System.Drawing;
using System.Windows.Forms;
using NAudio.Wave;

namespace StemMix;

public partial class MainForm
{
    private Form? chordWindow;

    private static readonly (string Name, Color Value)[] ChordColors =
    {
        ("Verde", Color.FromArgb(0, 232, 0)), ("Vermelho", Color.FromArgb(237, 28, 36)),
        ("Amarelo", Color.FromArgb(255, 215, 0)), ("Azul", Color.FromArgb(60, 160, 255)),
        ("Laranja", Color.FromArgb(255, 140, 0)), ("Branco", Color.White)
    };

    // Stem vazio = padrao (guitarra, piano, baixo e outros)
    private static readonly (string Name, string Stem)[] ChordSources =
    {
        ("Padrão", ""), ("Guitarra", "guitar"), ("Piano", "piano"),
        ("Baixo", "bass"), ("Outros", "other"), ("Voz", "vocals")
    };

    private static readonly string ChordSettingsFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StemMix", "chords.txt");

    private void AddChordButton(Control top)
    {
        chordWindow = CreateSkinWindow("StemMix Acordes",
            new Size(LogicalToDeviceUnits(320), LogicalToDeviceUnits(220)), false);
        var view = new ChordView { Dock = DockStyle.Fill };
        var detector = new ChordDetector();

        ComboBox Combo(IEnumerable<string> items)
        {
            var combo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat,
                BackColor = Color.Black, ForeColor = Color.Gainsboro,
                Width = LogicalToDeviceUnits(100), TabStop = false
            };
            combo.Items.AddRange(items.Cast<object>().ToArray());
            combo.SelectedIndex = 0;
            return combo;
        }
        Label Caption(string text) => new()
            { Text = text, AutoSize = true, ForeColor = Color.Gainsboro, Margin = new Padding(3, 7, 0, 0) };

        var colorBox = Combo(ChordColors.Select(c => c.Name));
        var sourceBox = Combo(ChordSources.Select(s => s.Name));
        try
        {
            if (File.Exists(ChordSettingsFile))
            {
                var saved = File.ReadAllLines(ChordSettingsFile);
                if (saved.Length == 2)
                {
                    colorBox.SelectedIndex = Math.Max(0, colorBox.Items.IndexOf(saved[0]));
                    sourceBox.SelectedIndex = Math.Max(0, sourceBox.Items.IndexOf(saved[1]));
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            AppLog.Write($"Acordes: {ex.Message}");
        }

        void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ChordSettingsFile)!);
                File.WriteAllLines(ChordSettingsFile, new[] { colorBox.Text, sourceBox.Text });
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                AppLog.Write($"Acordes: {ex.Message}");
            }
        }

        view.Ink = ChordColors[colorBox.SelectedIndex].Value;
        colorBox.SelectedIndexChanged += (_, _) =>
        {
            view.Ink = ChordColors[colorBox.SelectedIndex].Value;
            view.Invalidate();
            Save();
        };
        sourceBox.SelectedIndexChanged += (_, _) =>
        {
            detector.Reset();
            view.Show("-", 0);
            Save();
        };

        var options = new FlowLayoutPanel
            { Dock = DockStyle.Top, Height = LogicalToDeviceUnits(30), WrapContents = false };
        options.Controls.AddRange(new Control[]
            { Caption("Cor"), colorBox, Caption("Origem"), sourceBox });
        chordWindow.Controls.Add(view);
        chordWindow.Controls.Add(options);

        var busy = false;
        var timer = new System.Windows.Forms.Timer(components!) { Interval = 300 };
        timer.Tick += async (_, _) =>
        {
            if (busy) return;
            if (!chordWindow.Visible || stems is null)
            {
                detector.Reset();
                view.Show("-", 0);
                return;
            }
            if (mixer is not { PlaybackState: PlaybackState.Playing } player) return;

            var source = sourceBox.SelectedIndex;
            var chosen = ChordSources[source].Stem;
            var list = stems
                .Where(s => chosen == ""
                    ? s.Name.ToLowerInvariant() is "guitar" or "piano" or "bass" or "other"
                    : s.Name.Equals(chosen, StringComparison.OrdinalIgnoreCase))
                .Select(s => (s.FilePath,
                    chosen == "" && s.Name.Equals("bass", StringComparison.OrdinalIgnoreCase)))
                .ToList();
            var time = player.CurrentTime;
            busy = true;
            try
            {
                var (chord, confidence) = await Task.Run(() => detector.Analyze(list, time));
                // Descarta o resultado se a origem mudou durante a analise
                if (!view.IsDisposed && source == sourceBox.SelectedIndex) view.Show(chord, confidence);
            }
            catch (Exception ex)
            {
                AppLog.Write($"Acordes: {ex.Message}");
                if (!view.IsDisposed) view.Show("?", 0);
            }
            finally { busy = false; }
        };
        timer.Start();
        FormClosed += (_, _) => detector.Dispose();

        var button = new Button
        {
            Text = "AC", TabStop = false, Margin = Padding.Empty, Padding = Padding.Empty,
            FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(185, 191, 204),
            ForeColor = Color.Black, Font = new Font("Tahoma", 7F, FontStyle.Bold),
            UseVisualStyleBackColor = false
        };
        void Place()
        {
            var z = top.ClientSize.Width / 275f;
            button.SetBounds((int)(244 * z), (int)(20 * z), (int)(22 * z), (int)(13 * z));
        }
        button.Click += (_, _) => ToggleWindow(chordWindow, false);
        top.Controls.Add(button);
        top.SizeChanged += (_, _) => Place();
        Shown += (_, _) => Place();
        Place();
    }

    private sealed class ChordView : Control
    {
        private string chord = "-";
        private int confidence;

        [System.ComponentModel.DesignerSerializationVisibility(
            System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public Color Ink { get; set; }

        public ChordView()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        public void Show(string value, int percent)
        {
            if (chord == value && confidence == percent) return;
            (chord, confidence) = (value, percent);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Color.FromArgb(28, 30, 38));
            var size = Height * 0.62f;
            using (var probe = new Font("Segoe UI", size, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                var width = TextRenderer.MeasureText(chord, probe).Width;
                if (width > Width) size *= (float)Width / width;
            }
            using var font = new Font("Segoe UI", size, FontStyle.Regular, GraphicsUnit.Pixel);
            TextRenderer.DrawText(e.Graphics, chord, font, ClientRectangle, Ink,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            if (confidence > 0)
                TextRenderer.DrawText(e.Graphics, $"{confidence}%", Font, ClientRectangle,
                    Color.Gray, TextFormatFlags.Right | TextFormatFlags.Bottom);
        }
    }
}
