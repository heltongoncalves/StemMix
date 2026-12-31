using System.Runtime.CompilerServices;

namespace StemMix;

internal static class WinampScaler
{
    private sealed class Original
    {
        public Font Font = null!;
        public Font? Created;
        public Rectangle Bounds;
        public Padding Margin, Padding;
        public Size Minimum;
        public float[] Columns = [], Rows = [];
        public int ItemHeight;
    }

    public static void Attach(Form form)
    {
        var originals = new ConditionalWeakTable<Control, Original>();
        var timer = new System.Windows.Forms.Timer { Interval = 60 };
        var baseSize = Size.Empty;

        void Queue() { if (!baseSize.IsEmpty) { timer.Stop(); timer.Start(); } }

        void Capture(Control c)
        {
            if (!originals.TryGetValue(c, out _))
            {
                var o = new Original
                {
                    Font = c.Font, Bounds = c.Bounds, Margin = c.Margin,
                    Padding = c.Padding, Minimum = c.MinimumSize
                };
                if (c is TableLayoutPanel t)
                {
                    o.Columns = t.ColumnStyles.Cast<ColumnStyle>().Select(s => s.Width).ToArray();
                    o.Rows = t.RowStyles.Cast<RowStyle>().Select(s => s.Height).ToArray();
                }
                if (c is ListBox l) o.ItemHeight = l.ItemHeight;
                if (c is ContainerControl cc) cc.AutoScaleMode = AutoScaleMode.None;
                originals.Add(c, o);
                c.ControlAdded += (_, _) => Queue();
            }
            foreach (Control child in c.Controls) Capture(child);
        }

        void Apply(Control c, float f)
        {
            if (!originals.TryGetValue(c, out var o)) return;
            int S(int v) => (int)Math.Round(v * f);
            Padding P(Padding p) => new(S(p.Left), S(p.Top), S(p.Right), S(p.Bottom));

            c.SuspendLayout();
            var previous = o.Created;
            o.Created = new Font(o.Font.FontFamily, o.Font.Size * f, o.Font.Style, o.Font.Unit);
            c.Font = o.Created;
            previous?.Dispose();

            c.Margin = P(o.Margin);
            c.Padding = P(o.Padding);
            c.MinimumSize = new Size(S(o.Minimum.Width), S(o.Minimum.Height));
            c.Bounds = new Rectangle(S(o.Bounds.X), S(o.Bounds.Y), S(o.Bounds.Width), S(o.Bounds.Height));

            if (c is TableLayoutPanel t)
            {
                for (var i = 0; i < Math.Min(o.Columns.Length, t.ColumnStyles.Count); i++)
                    if (t.ColumnStyles[i].SizeType == SizeType.Absolute) t.ColumnStyles[i].Width = o.Columns[i] * f;
                for (var i = 0; i < Math.Min(o.Rows.Length, t.RowStyles.Count); i++)
                    if (t.RowStyles[i].SizeType == SizeType.Absolute) t.RowStyles[i].Height = o.Rows[i] * f;
            }
            if (c is ListBox l && l.DrawMode == DrawMode.OwnerDrawFixed)
                l.ItemHeight = Math.Min(255, Math.Max(1, S(o.ItemHeight)));

            foreach (Control child in c.Controls) Apply(child, f);
            c.ResumeLayout(true);
            c.Invalidate();
        }

        timer.Tick += (_, _) =>
        {
            timer.Stop();
            if (form.WindowState == FormWindowState.Minimized) return;
            var f = Math.Clamp(Math.Min(
                (float)form.ClientSize.Width / baseSize.Width,
                (float)form.ClientSize.Height / baseSize.Height), 0.7F, 2.5F);
            form.SuspendLayout();
            foreach (Control c in form.Controls) Capture(c);
            foreach (Control c in form.Controls) Apply(c, f);
            form.ResumeLayout(true);
        };

        form.AutoScaleMode = AutoScaleMode.None;
        form.Shown += (_, _) =>
        {
            baseSize = form.ClientSize;
            foreach (Control c in form.Controls) Capture(c);
        };
        form.SizeChanged += (_, _) => Queue();
        form.FormClosed += (_, _) => timer.Dispose();
    }
}
