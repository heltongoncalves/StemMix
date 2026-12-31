using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace StemMix;

public partial class MainForm
{
    // Desenhado numa grade de 275 x 116, a mesma do Winamp, e escalado pela largura.
    private sealed class WinampEqView : Control
    {
        private static readonly string[] Names =
            { "PREAMP", "60", "170", "310", "600", "1K", "3K", "6K", "12K", "14K", "16K" };

        // Ganhos aproximados (dB) para 60, 170, 310, 600, 1K, 3K, 6K, 12K, 14K, 16K
        private static readonly (string Name, float[] Gains)[] Presets =
        {
            ("Classical", new float[] { 0, 0, 0, 0, 0, 0, -4, -4, -4, -6 }),
            ("Club", new float[] { 0, 0, 2, 4, 4, 4, 2, 0, 0, 0 }),
            ("Dance", new float[] { 6, 4, 1, 0, 0, -4, -4, -4, 0, 0 }),
            ("Flat", new float[10]),
            ("Full Bass", new float[] { 6, 6, 6, 4, 1, -3, -5, -6, -7, -7 }),
            ("Full Bass & Treble", new float[] { 4, 4, 0, -5, -3, 1, 5, 7, 7, 7 }),
            ("Full Treble", new float[] { -6, -6, -6, -3, 2, 7, 10, 10, 10, 11 }),
            ("Laptop speakers/headphones", new float[] { 3, 7, 3, -2, -1, 1, 3, 6, 8, 9 }),
            ("Large hall", new float[] { 6, 6, 4, 4, 0, -3, -3, -3, 0, 0 }),
            ("Live", new float[] { -3, 0, 3, 4, 4, 4, 3, 2, 2, 2 }),
            ("Party", new float[] { 5, 5, 0, 0, 0, 0, 0, 0, 5, 5 }),
            ("Pop", new float[] { -1, 3, 5, 5, 3, -1, -2, -2, -1, -1 }),
            ("Reggae", new float[] { 0, 0, 0, -4, 0, 4, 4, 0, 0, 0 }),
            ("Rock", new float[] { 5, 3, -4, -5, -2, 3, 6, 7, 7, 7 }),
            ("Ska", new float[] { -2, -3, -3, 0, 3, 4, 6, 6, 7, 6 }),
            ("Soft", new float[] { 3, 1, 0, -1, 0, 3, 5, 6, 7, 8 }),
            ("Soft Rock", new float[] { 3, 3, 1, 0, -3, -4, -2, 0, 2, 6 }),
            ("Techno", new float[] { 5, 4, 0, -4, -3, 0, 5, 6, 6, 5 })
        };

        private static readonly RectangleF OnButton = new(9, 4, 25, 12);
        private static readonly RectangleF AutoButton = new(34, 4, 32, 12);
        private static readonly RectangleF PresetButton = new(222, 4, 44, 12);
        private const float Top0 = 38, Bottom0 = 100;

        private readonly MainForm owner;
        private readonly ContextMenuStrip menu = new();
        private readonly Font font = new("Tahoma", 7, FontStyle.Bold, GraphicsUnit.Pixel);
        private int dragging = -1;
        private bool auto;

        public WinampEqView(MainForm owner)
        {
            this.owner = owner;
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = SkinBack;
            foreach (var (name, gains) in Presets)
                menu.Items.Add(name, null, (_, _) =>
                    Apply(0, (float[])gains.Clone(), owner.globalEqualizerControl.IsEnabled));
        }

        private float Zoom => Math.Max(0.1f, Width / 275f);
        private static float ColumnX(int i) => i == 0 ? 24 : 76 + (i - 1) * 20;
        private static float GainY(float db) => Bottom0 - (db + 12) / 24f * (Bottom0 - Top0);

        private void Apply(float preamp, float[] gains, bool enabled)
        {
            if (owner.mixer is null) return;
            owner.globalEqualizerControl.SetState(preamp, gains, enabled);
            owner.GlobalEqualizerControl_GainChanged(this, EventArgs.Empty);
            Invalidate();
        }

        private void Drag(float y)
        {
            var db = (float)Math.Round(Math.Clamp((Bottom0 - y) * 24f / (Bottom0 - Top0) - 12, -12, 12));
            var eq = owner.globalEqualizerControl;
            var preamp = eq.PreampGainDb;
            var gains = eq.GainsDb.ToArray();
            if (dragging == 0) preamp = db;
            else gains[dragging - 1] = db;
            Apply(preamp, gains, eq.IsEnabled);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            var p = new PointF(e.X / Zoom, e.Y / Zoom);
            var eq = owner.globalEqualizerControl;
            if (OnButton.Contains(p)) { Apply(eq.PreampGainDb, eq.GainsDb.ToArray(), !eq.IsEnabled); return; }
            if (AutoButton.Contains(p)) { auto = !auto; Invalidate(); return; }
            if (PresetButton.Contains(p)) { menu.Show(this, e.Location); return; }
            for (var i = 0; i < Names.Length; i++)
            {
                if (p.Y < Top0 - 5 || Math.Abs(p.X - ColumnX(i)) > 8) continue;
                dragging = i;
                Drag(p.Y);
                return;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (dragging >= 0) Drag(e.Y / Zoom);
        }

        protected override void OnMouseUp(MouseEventArgs e) => dragging = -1;

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.ScaleTransform(Zoom, Zoom);
            g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;

            var eq = owner.globalEqualizerControl;
            var gains = eq.GainsDb.ToArray();
            using var dark = new SolidBrush(SkinDark);
            using var button = new SolidBrush(SkinButtonColor);
            using var text = new SolidBrush(SkinText);
            using var level = new SolidBrush(eq.IsEnabled ? Color.FromArgb(230, 200, 40) : Color.Gray);
            using var curve = new Pen(eq.IsEnabled ? SkinGreen : Color.Gray, 1);
            using var grid = new Pen(Color.FromArgb(45, 55, 70), 0.5f);
            using var center = new StringFormat
                { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            void Button(RectangleF r, string label, bool lit)
            {
                g.FillRectangle(button, r);
                g.DrawRectangle(grid, r.X, r.Y, r.Width, r.Height);
                g.DrawString(label, font, lit ? Brushes.Lime : text, r, center);
            }

            Button(OnButton, "ON", eq.IsEnabled);
            Button(AutoButton, "AUTO", auto);
            Button(PresetButton, "PRESETS", false);

            // Grafico: ocupa todo o espaco entre AUTO e PRESETS
            var plot = RectangleF.FromLTRB(AutoButton.Right + 6, 2, PresetButton.Left - 6, 21);
            g.FillRectangle(dark, plot);
            for (var x = plot.Left; x <= plot.Right; x += plot.Width / 11)
                g.DrawLine(grid, x, plot.Top, x, plot.Bottom);
            var middle = plot.Top + plot.Height / 2;
            g.DrawLine(grid, plot.Left, middle, plot.Right, middle);
            var points = gains.Select((db, i) => new PointF(
                plot.Left + 3 + i * (plot.Width - 6) / (gains.Length - 1),
                middle - db / 12f * (plot.Height / 2 - 2))).ToArray();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.DrawCurve(curve, points, 0.3f);
            g.SmoothingMode = SmoothingMode.None;

            // Nome do preset se os valores forem identicos ao original; senao, Custom
            var preset = Math.Abs(eq.PreampGainDb) < 0.01f
                ? Presets.FirstOrDefault(p => p.Gains.Length == gains.Length &&
                    p.Gains.Zip(gains).All(v => Math.Abs(v.First - v.Second) < 0.01f)).Name
                : null;
            using var nameBrush = new SolidBrush(eq.IsEnabled ? SkinGreen : Color.Gray);
            g.DrawString((preset ?? "Custom").ToUpperInvariant(), font, nameBrush,
                new RectangleF(plot.X, plot.Y, plot.Width, 8), center);

            foreach (var db in new[] { 12, 0, -12 })
                g.DrawString($"{(db > 0 ? "+" : "")}{db} dB", font, text,
                    new RectangleF(32, GainY(db) - 5, 34, 10), center);

            for (var i = 0; i < Names.Length; i++)
            {
                var x = ColumnX(i);
                var y = GainY(i == 0 ? eq.PreampGainDb : gains[i - 1]);
                g.FillRectangle(dark, x - 3.5f, Top0 - 4, 7, Bottom0 - Top0 + 8);
                g.FillRectangle(level, x - 2, Top0 - 3, 4, Bottom0 - Top0 + 6);
                g.FillRectangle(button, x - 6, y - 3, 12, 6);
                g.DrawRectangle(Pens.Silver, x - 6, y - 3, 12, 6);
                g.DrawString(Names[i], font, text,
                    new RectangleF(x - (i == 0 ? 17 : 12), 105, i == 0 ? 34 : 24, 10), center);
            }
        }
    }
}
