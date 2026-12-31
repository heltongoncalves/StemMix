using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace StemMix;

public partial class MainForm
{
    private static readonly Color SkinBack = Color.FromArgb(29, 32, 40);
    private static readonly Color SkinDark = Color.FromArgb(10, 12, 16);
    private static readonly Color SkinButtonColor = Color.FromArgb(46, 50, 62);
    private static readonly Color SkinGreen = Color.FromArgb(30, 215, 96);
    private static readonly Color SkinText = Color.FromArgb(190, 196, 208);

    private const int EqHeight = 180;
    private const int StemsHeight = 340;

    private void ApplyWinampSkin()
    {
        SuspendLayout();

        var root = SkinTable(1, 8);
        root.Padding = new Padding(4);
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var h in new[] { 18, 176, 18, EqHeight, 0 })
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));

        // Visor
        var lcd = SkinTable(2, 3);
        lcd.BackColor = SkinDark;
        lcd.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        lcd.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        lcd.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        lcd.RowStyles.Add(new RowStyle(SizeType.Percent, 30));
        lcd.RowStyles.Add(new RowStyle(SizeType.Percent, 30));
        SkinLabel(elapsedTimeLabel, 28F, ContentAlignment.MiddleCenter);
        SkinLabel(fileLabel, 10F, ContentAlignment.MiddleLeft);
        SkinLabel(durationLabel, 8F, ContentAlignment.MiddleLeft);
        SkinLabel(statusLabel, 8F, ContentAlignment.MiddleLeft);
        lcd.Controls.Add(elapsedTimeLabel, 0, 0);
        lcd.SetRowSpan(elapsedTimeLabel, 3);
        lcd.Controls.Add(fileLabel, 1, 0);
        lcd.Controls.Add(durationLabel, 1, 1);
        lcd.Controls.Add(statusLabel, 1, 2);

        // Volume e posicao
        var volume = new WinSlider { Dock = DockStyle.Fill };
        volume.Changed = v =>
        {
            if (mixer is null) return;
            controller.SetMasterVolume(v * 2f);
            if (masterChannel is not null) masterChannel.Volume = v * 2f;
            MarkProjectDirty();
        };
        var position = new WinSlider { Dock = DockStyle.Fill };
        position.Changed = v =>
        {
            if (mixer is null) return;
            mixer.Seek(TimeSpan.FromTicks((long)(mixer.Duration.Ticks * v)));
            UpdatePlaybackPosition();
        };

        var eq = new WinampEqView(this) { Dock = DockStyle.Fill, Margin = Padding.Empty };

        var transport = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, WrapContents = false,
            BackColor = SkinBack, Margin = Padding.Empty
        };
        foreach (var button in new[] { previousButton, playButton, pauseButton, stopButton, nextButton })
        {
            SkinBevel(button, 40, 28);
            transport.Controls.Add(button);
        }

        void Toggle(string text, int titleRow, int row, int height, Control content, bool open)
        {
            var button = new Button { Text = text };
            SkinBevel(button, 56, 24);
            button.Margin = new Padding(8, 5, 0, 0);
            button.ForeColor = open ? SkinGreen : SkinText;
            content.Visible = open;
            button.Click += (_, _) =>
            {
                open = !open;
                button.ForeColor = open ? SkinGreen : SkinText;
                content.Visible = open;
                root.RowStyles[row].Height = open ? height : 0;
                if (titleRow >= 0) root.RowStyles[titleRow].Height = open ? 18 : 0;
                var delta = height + (titleRow >= 0 ? 18 : 0);
                var area = Screen.FromControl(this).WorkingArea;
                Height = Math.Min(area.Height, Height + (open ? delta : -delta));
                if (Bottom > area.Bottom) Top = Math.Max(area.Top, area.Bottom - Height);
            };
            transport.Controls.Add(button);
        }

        mixerLayout.Dock = DockStyle.Fill;
        globalEqualizerControl.Visible = false;
        mixerLayout.RowStyles[0].Height = 0;
        Toggle("EQ", 2, 3, EqHeight, eq, true);
        Toggle("STEMS", -1, 4, StemsHeight, mixerLayout, false);

        var main = SkinTable(1, 4);
        foreach (var h in new[] { 82, 24, 22, 40 })
            main.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
        main.Controls.Add(lcd, 0, 0);
        main.Controls.Add(volume, 0, 1);
        main.Controls.Add(position, 0, 2);
        main.Controls.Add(transport, 0, 3);

        // Playlist
        playlistContainer.Dock = DockStyle.Fill;
        playlistContainer.BackColor = SkinBack;
        playlistContainer.Padding = Padding.Empty;
        playlistListBox.ItemHeight = 18;
        playlistListBox.BackColor = SkinDark;
        foreach (var button in new[] { loadPlaylistButton, savePlaylistAsButton, addProjectsButton,
                                       removePlaylistItemButton, renamePlaylistButton })
        {
            SkinBevel(button, button == addProjectsButton ? 110 : 82, 24);
            button.Parent!.BackColor = SkinBack;
        }

        // Rodape
        var footer = SkinTable(2, 1);
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
        SkinLabel(progressLabel, 8F, ContentAlignment.MiddleLeft);
        progressBar.Dock = DockStyle.Fill;
        footer.Controls.Add(progressLabel, 0, 0);
        footer.Controls.Add(progressBar, 1, 0);

        root.Controls.Add(SkinTitle("STEMMIX"), 0, 0);
        root.Controls.Add(main, 0, 1);
        root.Controls.Add(SkinTitle("EQUALIZER"), 0, 2);
        root.Controls.Add(eq, 0, 3);
        root.Controls.Add(mixerLayout, 0, 4);
        root.Controls.Add(SkinTitle("PLAYLIST"), 0, 5);
        root.Controls.Add(playlistContainer, 0, 6);
        root.Controls.Add(footer, 0, 7);

        Controls.Remove(rootLayout);
        Controls.Add(root);
        root.BringToFront();

        playbackTimer.Tick += (_, _) =>
        {
            volume.SetValue((mixer?.MasterVolume ?? 1f) / 2f);
            position.SetValue(mixer is null || mixer.Duration <= TimeSpan.Zero
                ? 0f
                : (float)(mixer.CurrentTime.TotalSeconds / mixer.Duration.TotalSeconds));
            eq.Invalidate();
        };

        MinimumSize = new Size(620, 500);
        ClientSize = new Size(640, 680);
        ResumeLayout(true);
    }

    private static TableLayoutPanel SkinTable(int columns, int rows) => new()
    {
        Dock = DockStyle.Fill, ColumnCount = columns, RowCount = rows,
        BackColor = SkinBack, Margin = Padding.Empty
    };

    private static void SkinLabel(Label label, float size, ContentAlignment align)
    {
        label.Dock = DockStyle.Fill;
        label.Margin = Padding.Empty;
        label.Font = new Font("Consolas", size, FontStyle.Bold);
        label.ForeColor = SkinGreen;
        label.BackColor = SkinDark;
        label.TextAlign = align;
        label.AutoEllipsis = true;
    }

    private static Panel SkinTitle(string text)
    {
        var bar = new Panel { Dock = DockStyle.Fill, BackColor = SkinBack, Margin = Padding.Empty };
        var font = new Font("Tahoma", 7.5F, FontStyle.Bold);
        bar.Resize += (_, _) => bar.Invalidate();
        bar.Paint += (_, e) =>
        {
            var width = TextRenderer.MeasureText(text, font).Width + 12;
            var left = (bar.Width - width) / 2;
            using var pen = new Pen(Color.FromArgb(90, 96, 112));
            foreach (var y in new[] { 7, 11 })
            {
                e.Graphics.DrawLine(pen, 6, y, left, y);
                e.Graphics.DrawLine(pen, left + width, y, bar.Width - 6, y);
            }
            TextRenderer.DrawText(e.Graphics, text, font, bar.ClientRectangle, SkinText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };
        return bar;
    }

    private static void SkinBevel(Button button, int width, int height)
    {
        button.AutoSize = false;
        button.Size = new Size(width, height);
        button.Margin = new Padding(0, 3, 3, 0);
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = Color.FromArgb(80, 86, 104);
        button.FlatAppearance.BorderSize = 1;
        button.BackColor = SkinButtonColor;
        button.ForeColor = SkinText;
        button.Font = new Font("Tahoma", 8F, FontStyle.Bold);
    }

    private static void DrawThumb(Graphics g, Rectangle r)
    {
        using var fill = new SolidBrush(Color.FromArgb(90, 96, 112));
        using var edge = new Pen(Color.FromArgb(170, 176, 190));
        g.FillRectangle(fill, r);
        g.DrawRectangle(edge, r);
    }

    private sealed class WinSlider : Control
    {
        public Action<float>? Changed;
        private float value;
        private bool dragging;

        public WinSlider()
        {
            DoubleBuffered = true;
            BackColor = SkinBack;
        }

        public void SetValue(float v)
        {
            if (dragging) return;
            value = Math.Clamp(v, 0f, 1f);
            Invalidate();
        }

        private void Drag(int x)
        {
            value = Math.Clamp((x - 10f) / Math.Max(1, Width - 20), 0f, 1f);
            Invalidate();
            Changed?.Invoke(value);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            dragging = true;
            Drag(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging) Drag(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e) => dragging = false;

        protected override void OnPaint(PaintEventArgs e)
        {
            var y = Height / 2;
            var x = 10 + (int)(value * (Width - 20));
            using var track = new SolidBrush(SkinDark);
            using var level = new SolidBrush(SkinGreen);
            e.Graphics.FillRectangle(track, 2, y - 3, Width - 4, 7);
            e.Graphics.FillRectangle(level, 3, y - 2, x - 3, 5);
            DrawThumb(e.Graphics, new Rectangle(x - 8, y - 7, 16, 14));
        }
    }

    private sealed class WinEq : Control
    {
        private static readonly string[] Names =
            { "PRE", "60", "170", "310", "600", "1K", "3K", "6K", "12K", "14K", "16K" };
        private readonly MainForm owner;
        private readonly ContextMenuStrip presets = new();
        private readonly Font font = new("Tahoma", 7.5F, FontStyle.Bold);
        private int dragging = -1;

        private int Span => Math.Min(Width - 16, 520);
        private int X0 => (Width - Span) / 2;
        private Rectangle OnButton => new(X0, 8, 40, 20);
        private Rectangle PresetButton => new(X0 + Span - 72, 8, 72, 20);

        public WinEq(MainForm owner)
        {
            this.owner = owner;
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = SkinBack;
            Add("Flat", new float[10]);
            Add("Bass Boost", new float[] { 8, 6, 4, 2, 0, 0, 0, 0, 0, 0 });
            Add("Vocal", new float[] { -3, -2, 0, 2, 4, 4, 3, 1, 0, -1 });
            Add("Rock", new float[] { 5, 4, 2, -1, -2, 1, 3, 4, 5, 5 });
        }

        private EqualizerState State => new(
            owner.globalEqualizerControl.PreampGainDb,
            owner.globalEqualizerControl.GainsDb,
            owner.globalEqualizerControl.IsEnabled);

        private sealed record EqualizerState(float Preamp, float[] Gains, bool Enabled);

        private void Add(string name, float[] gains) =>
            presets.Items.Add(name, null, (_, _) => Apply(State with { Preamp = 0, Gains = gains }));

        private void Apply(EqualizerState s)
        {
            if (owner.mixer is null) return;
            owner.globalEqualizerControl.SetState(s.Preamp, s.Gains, s.Enabled);
            owner.GlobalEqualizerControl_GainChanged(this, EventArgs.Empty);
            Invalidate();
        }

        private int ColumnX(int i) => i == 0 ? X0 + 20 : X0 + 90 + (i - 1) * (Span - 110) / 9;
        private int Top0 => 58;
        private int Bottom0 => Height - 22;
        private int GainY(float db) => Bottom0 - (int)((db + 12) / 24f * (Bottom0 - Top0));

        private void Drag(int y)
        {
            var db = (float)Math.Round(Math.Clamp((Bottom0 - y) * 24f / (Bottom0 - Top0) - 12, -12, 12));
            var s = State;
            if (dragging == 0) s = s with { Preamp = db };
            else s.Gains[dragging - 1] = db;
            Apply(s);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (OnButton.Contains(e.Location)) { Apply(State with { Enabled = !State.Enabled }); return; }
            if (PresetButton.Contains(e.Location)) { presets.Show(this, e.Location); return; }
            for (var i = 0; i < Names.Length; i++)
            {
                if (e.Y < Top0 - 8 || Math.Abs(e.X - ColumnX(i)) > 14) continue;
                dragging = i;
                Drag(e.Y);
                return;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging >= 0) Drag(e.Y);
        }

        protected override void OnMouseUp(MouseEventArgs e) => dragging = -1;

        private static Color GainColor(float db)
        {
            var t = Math.Clamp((db + 12f) / 24f, 0f, 1f);
            return t < 0.5f
                ? Color.FromArgb((int)(t * 2 * 230), 200, 30)
                : Color.FromArgb(230, (int)((1 - t) * 2 * 200), 30);
        }

        private static void DrawRaised(Graphics g, Rectangle r)
        {
            using var fill = new LinearGradientBrush(r,
                Color.FromArgb(215, 218, 226), Color.FromArgb(128, 132, 148),
                LinearGradientMode.Vertical);
            g.FillRectangle(fill, r);
            ControlPaint.DrawBorder3D(g, r, Border3DStyle.Raised);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            var s = State;
            var color = s.Enabled ? SkinGreen : Color.DimGray;
            var ink = Color.FromArgb(20, 22, 30);
            using var dark = new SolidBrush(SkinDark);
            using var gridPen = new Pen(Color.FromArgb(48, 54, 70));

            DrawRaised(g, OnButton);
            DrawRaised(g, PresetButton);
            using (var led = new SolidBrush(color))
                g.FillRectangle(led, OnButton.X + 5, OnButton.Y + 7, 5, 5);
            TextRenderer.DrawText(g, "ON", font,
                new Rectangle(OnButton.X + 10, OnButton.Y, OnButton.Width - 10, OnButton.Height), ink);
            TextRenderer.DrawText(g, "PRESETS", font, PresetButton, ink);

            var plot = new Rectangle(Width / 2 - 70, 4, 140, 40);
            g.FillRectangle(dark, plot);
            for (var x = plot.X + 14; x < plot.Right; x += 14)
                g.DrawLine(gridPen, x, plot.Y, x, plot.Bottom - 1);
            g.DrawLine(gridPen, plot.X, plot.Y + 20, plot.Right - 1, plot.Y + 20);
            g.DrawRectangle(gridPen, plot);

            using var gradient = new LinearGradientBrush(plot,
                Color.Red, Color.Lime, LinearGradientMode.Vertical);
            gradient.InterpolationColors = new ColorBlend
            {
                Colors = new[] { Color.Red, Color.Yellow, Color.Lime },
                Positions = new[] { 0f, 0.5f, 1f }
            };
            using var curvePen = s.Enabled ? new Pen(gradient, 1.8f) : new Pen(Color.Gray, 1.8f);
            var points = s.Gains.Select((db, i) => new PointF(
                plot.X + 5 + i * (plot.Width - 10) / 9f,
                plot.Y + plot.Height / 2f - db / 12f * 17)).ToArray();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.DrawCurve(curvePen, points);
            g.SmoothingMode = SmoothingMode.None;

            var scaleX = (ColumnX(0) + ColumnX(1)) / 2;
            foreach (var (label, db) in new[] { ("+12 dB", 12f), ("0 dB", 0f), ("-12 dB", -12f) })
                TextRenderer.DrawText(g, label, font,
                    new Rectangle(scaleX - 24, GainY(db) - 7, 48, 14), SkinText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            for (var i = 0; i < Names.Length; i++)
            {
                var x = ColumnX(i);
                var db = i == 0 ? s.Preamp : s.Gains[i - 1];
                var y = GainY(db);
                var track = new Rectangle(x - 6, Top0 - 7, 13, Bottom0 - Top0 + 14);
                g.FillRectangle(dark, track);
                using (var level = new SolidBrush(s.Enabled ? GainColor(db) : Color.DimGray))
                    g.FillRectangle(level, x - 4, track.Y + 2, 9, track.Height - 4);
                g.DrawRectangle(gridPen, track);
                var thumb = new Rectangle(x - 8, y - 6, 17, 12);
                DrawRaised(g, thumb);
                g.DrawLine(Pens.Black, thumb.X + 4, y, thumb.Right - 5, y);
                TextRenderer.DrawText(g, Names[i], font,
                    new Rectangle(x - 20, Height - 16, 40, 14), SkinText,
                    TextFormatFlags.HorizontalCenter);
            }
        }
    }
}
