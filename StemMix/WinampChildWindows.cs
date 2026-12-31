using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace StemMix;

internal static class WinampChildWindows
{
    private const int TitleHeight = 20;
    private const int Edge = 4;
    private const int SnapDistance = 15;

    private static readonly List<Form> Children = new();
    private static Form? main;
    private static Point lastMain;
    private static Size lastSize;

    public static void Attach(Form owner)
    {
        main = owner;
        owner.Shown += (_, _) => Remember();
        owner.SizeChanged += (_, _) => Remember();
        owner.LocationChanged += (_, _) => MoveDocked();
        Application.Idle += Scan;
        owner.FormClosed += (_, _) => Application.Idle -= Scan;
    }

    private static void Remember()
    {
        lastMain = main!.Location;
        lastSize = main.Size;
    }

    private static void Scan(object? sender, EventArgs e)
    {
        Children.RemoveAll(f => f.IsDisposed);
        var found = Application.OpenForms.Cast<Form>()
            .Where(f => f != main && f.Visible && !Children.Contains(f) &&
                        f.Text is "StemMix Equalizer" or "StemMix Stems" or "StemMix Acordes")
            .ToList();
        foreach (var form in found) Skin(form);
    }

    private static void Skin(Form form)
    {
        Children.Add(form);
        Frame(form);
    }

    internal static void Frame(Form form)
    {
        var size = form.ClientSize;
        var location = form.Location;
        var content = form.Controls.Cast<Control>().ToArray();
        var host = new Panel { Dock = DockStyle.Fill, BackColor = form.BackColor, Size = size };

        form.SuspendLayout();
        form.Controls.Clear();
        host.Controls.AddRange(content);
        form.AutoSize = false;
        form.MinimumSize = Size.Empty;
        form.MaximumSize = Size.Empty;
        form.FormBorderStyle = FormBorderStyle.None;
        form.Padding = new Padding(Edge);
        form.BackColor = Color.FromArgb(56, 56, 86);
        form.ClientSize = new Size(size.Width + Edge * 2, size.Height + TitleHeight + Edge * 2);
        form.Controls.Add(host);
        form.Controls.Add(new TitleBar(form) { Dock = DockStyle.Top, Height = TitleHeight });
        form.Location = location;
        form.Owner ??= main;
        form.ResumeLayout(true);
    }

    private static bool Touches(Rectangle a, Rectangle b) =>
        a.Left <= b.Right && a.Right >= b.Left && a.Top <= b.Bottom && a.Bottom >= b.Top;

    private static void MoveDocked()
    {
        if (main is null || main.WindowState != FormWindowState.Normal) return;
        // Redimensionar ou maximizar nao arrasta as outras janelas
        if (main.Size != lastSize) { Remember(); return; }

        var dx = main.Left - lastMain.X;
        var dy = main.Top - lastMain.Y;
        var docked = new List<Rectangle> { new(lastMain, lastSize) };
        var pending = Children.Where(f => !f.IsDisposed && f.Visible).ToList();
        for (var i = 0; i < docked.Count; i++)
        {
            foreach (var form in pending.Where(f => Touches(f.Bounds, docked[i])).ToList())
            {
                pending.Remove(form);
                docked.Add(form.Bounds);
                form.Location = new Point(form.Left + dx, form.Top + dy);
            }
        }
        Remember();
    }

    private static Point Snap(Form form, Point wanted)
    {
        var r = new Rectangle(wanted, form.Size);
        int x = wanted.X, y = wanted.Y;
        int bestX = SnapDistance + 1, bestY = SnapDistance + 1;

        void TryX(int value)
        {
            var d = Math.Abs(value - wanted.X);
            if (d < bestX) { bestX = d; x = value; }
        }
        void TryY(int value)
        {
            var d = Math.Abs(value - wanted.Y);
            if (d < bestY) { bestY = d; y = value; }
        }

        // No splash a janela principal ainda nao existe
        var targets = Children.Where(f => f != form && !f.IsDisposed && f.Visible).ToList();
        if (main is not null) targets.Add(main);
        foreach (var t in targets.Select(f => f.Bounds))
        {
            if (r.Top <= t.Bottom + SnapDistance && r.Bottom >= t.Top - SnapDistance)
            {
                TryX(t.Right);
                TryX(t.Left - r.Width);
                TryX(t.Left);
                TryX(t.Right - r.Width);
            }
            if (r.Left <= t.Right + SnapDistance && r.Right >= t.Left - SnapDistance)
            {
                TryY(t.Bottom);
                TryY(t.Top - r.Height);
                TryY(t.Top);
                TryY(t.Bottom - r.Height);
            }
        }
        return new Point(x, y);
    }

    private sealed class TitleBar : Control
    {
        private readonly Form form;
        private Point startCursor, startForm;
        private bool dragging;

        public TitleBar(Form owner)
        {
            form = owner;
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        private float Zoom => Math.Max(0.1f, Height / (float)TitleHeight);
        private RectangleF CloseArea => new(Width / Zoom - 18, 4, 12, 12);
        private bool OnClose(Point p) => CloseArea.Contains(p.X / Zoom, p.Y / Zoom);

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.ScaleTransform(Zoom, Zoom);
            var width = Width / Zoom;

            using (var back = new LinearGradientBrush(new RectangleF(0, 0, width, TitleHeight),
                Color.FromArgb(52, 52, 92), Color.FromArgb(18, 18, 36), LinearGradientMode.Vertical))
                g.FillRectangle(back, 0, 0, width, TitleHeight);

            using var font = new Font("Tahoma", 9, FontStyle.Bold, GraphicsUnit.Pixel);
            using var format = new StringFormat
                { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            var title = string.Join(" ", form.Text.ToUpperInvariant().ToCharArray());
            var half = g.MeasureString(title, font).Width / 2 + 6;
            var center = width / 2;

            using var gold = new Pen(Color.FromArgb(214, 190, 120));
            using var shade = new Pen(Color.FromArgb(110, 96, 60));
            foreach (var y in new[] { 7, 12 })
            {
                foreach (var (from, to) in new[] { (20f, center - half), (center + half, width - 24) })
                {
                    if (to <= from) continue;
                    g.DrawLine(gold, from, y, to, y);
                    g.DrawLine(shade, from, y + 1, to, y + 1);
                }
            }
            g.DrawString(title, font, Brushes.White, new RectangleF(0, 0, width, TitleHeight), format);

            g.FillRectangle(Brushes.Silver, 5, 4, 11, 11);
            g.FillPolygon(Brushes.DarkOrange, new PointF[] { new(8, 6), new(14, 9.5f), new(8, 13) });

            var r = CloseArea;
            using var fill = new LinearGradientBrush(r, Color.FromArgb(225, 230, 238),
                Color.FromArgb(125, 132, 155), LinearGradientMode.Vertical);
            g.FillRectangle(fill, r);
            g.DrawRectangle(Pens.Black, r.X, r.Y, r.Width, r.Height);
            g.DrawLine(Pens.Black, r.X + 3, r.Y + 3, r.X + 9, r.Y + 9);
            g.DrawLine(Pens.Black, r.X + 9, r.Y + 3, r.X + 3, r.Y + 9);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || OnClose(e.Location)) return;
            dragging = true;
            startCursor = Cursor.Position;
            startForm = form.Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!dragging) return;
            var cursor = Cursor.Position;
            form.Location = Snap(form, new Point(
                startForm.X + cursor.X - startCursor.X,
                startForm.Y + cursor.Y - startCursor.Y));
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            var close = !dragging && e.Button == MouseButtons.Left && OnClose(e.Location);
            dragging = false;
            if (close) form.Close();
        }
    }
}
