using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace StemMix;

public partial class MainForm
{
    private const int TitleHeight = 20;
    private const int ResizeGrip = 4;

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr handle, int message, IntPtr wParam, IntPtr lParam);

    private void ApplyWinampTitleBar()
    {
        FormBorderStyle = FormBorderStyle.None;
        Padding = new Padding(ResizeGrip);
        BackColor = Color.FromArgb(56, 56, 86);

        var bar = new WinampTitleBar(this) { Dock = DockStyle.Top, Height = TitleHeight };
        Controls.Add(bar);
        bar.SendToBack(); // fica acima do menu
        Height += TitleHeight;
    }

    private void ToggleMaximize()
    {
        if (WindowState == FormWindowState.Maximized)
        {
            WindowState = FormWindowState.Normal;
            return;
        }
        var screen = Screen.FromControl(this);
        var area = screen.WorkingArea;
        area.Offset(-screen.Bounds.X, -screen.Bounds.Y);
        MaximizedBounds = area; // nao cobre a barra de tarefas
        WindowState = FormWindowState.Maximized;
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.Style |= 0x20000; // minimizar pela barra de tarefas
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg != 0x84 || WindowState != FormWindowState.Normal) return;

        var value = m.LParam.ToInt64();
        var p = PointToClient(new Point((short)value, (short)(value >> 16)));
        var left = p.X < ResizeGrip;
        var right = p.X >= ClientSize.Width - ResizeGrip;
        var top = p.Y < ResizeGrip;
        var bottom = p.Y >= ClientSize.Height - ResizeGrip;

        var hit = top && left ? 13 : top && right ? 14
            : bottom && left ? 16 : bottom && right ? 17
            : left ? 10 : right ? 11 : top ? 12 : bottom ? 15 : 0;
        if (hit != 0) m.Result = (IntPtr)hit;
    }

    private sealed class WinampTitleBar : Control
    {
        private readonly MainForm form;

        public WinampTitleBar(MainForm owner)
        {
            form = owner;
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        private float Zoom => Math.Max(0.1f, Height / (float)TitleHeight);

        // 0 = minimizar, 1 = maximizar, 2 = fechar
        private RectangleF ButtonArea(int index) =>
            new(Width / Zoom - 48 + index * 15, 4, 12, 12);

        private int HitButton(Point point)
        {
            var p = new PointF(point.X / Zoom, point.Y / Zoom);
            for (var i = 0; i < 3; i++)
                if (ButtonArea(i).Contains(p)) return i;
            return -1;
        }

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
            const string title = "S T E M M I X";
            var half = g.MeasureString(title, font).Width / 2 + 6;
            var center = width / 2;

            using var gold = new Pen(Color.FromArgb(214, 190, 120));
            using var shade = new Pen(Color.FromArgb(110, 96, 60));
            foreach (var y in new[] { 7, 12 })
            {
                foreach (var (from, to) in new[] { (20f, center - half), (center + half, width - 54) })
                {
                    if (to <= from) continue;
                    g.DrawLine(gold, from, y, to, y);
                    g.DrawLine(shade, from, y + 1, to, y + 1);
                }
            }
            g.DrawString(title, font, Brushes.White, new RectangleF(0, 0, width, TitleHeight), format);

            // Icone
            g.FillRectangle(Brushes.Silver, 5, 4, 11, 11);
            g.FillPolygon(Brushes.DarkOrange, new PointF[] { new(8, 6), new(14, 9.5f), new(8, 13) });

            for (var i = 0; i < 3; i++)
            {
                var r = ButtonArea(i);
                using var fill = new LinearGradientBrush(r, Color.FromArgb(225, 230, 238),
                    Color.FromArgb(125, 132, 155), LinearGradientMode.Vertical);
                g.FillRectangle(fill, r);
                g.DrawRectangle(Pens.Black, r.X, r.Y, r.Width, r.Height);
                if (i == 0) g.FillRectangle(Brushes.Black, r.X + 3, r.Y + 8, 6, 2);
                else if (i == 1) g.DrawRectangle(Pens.Black, r.X + 3, r.Y + 3, 6, 5);
                else
                {
                    g.DrawLine(Pens.Black, r.X + 3, r.Y + 3, r.X + 9, r.Y + 9);
                    g.DrawLine(Pens.Black, r.X + 9, r.Y + 3, r.X + 3, r.Y + 9);
                }
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || HitButton(e.Location) >= 0) return;
            if (e.Clicks == 2)
            {
                form.ToggleMaximize();
                return;
            }
            if (form.WindowState == FormWindowState.Maximized) return;
            ReleaseCapture();
            SendMessage(form.Handle, 0xA1, (IntPtr)2, IntPtr.Zero); // arrastar
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            switch (HitButton(e.Location))
            {
                case 0: form.WindowState = FormWindowState.Minimized; break;
                case 1: form.ToggleMaximize(); break;
                case 2: form.Close(); break;
            }
        }
    }
}
