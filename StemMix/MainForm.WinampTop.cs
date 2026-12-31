using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using NAudio.Wave;

namespace StemMix;

public partial class MainForm
{
    private void ApplyWinampTop()
    {
        if (playlistContainer.Parent is not TableLayoutPanel root) return;

        var old = root.GetControlFromPosition(0, 1);
        if (old is not null)
        {
            root.Controls.Remove(old);
            old.Visible = false;
        }

        var top = new WinampTop(this) { Dock = DockStyle.Fill, Margin = Padding.Empty };
        root.Controls.Add(top, 0, 1);
        // Mantem topo e equalizador proporcionais a largura, mesmo apos o WinampScaler
        void Fit(int row, int logicalHeight)
        {
            var width = root.ClientSize.Width - root.Padding.Horizontal;
            var height = (int)(width / 275f * logicalHeight);
            if (width > 0 && root.RowStyles[row].Height > 0 &&
                Math.Abs(root.RowStyles[row].Height - height) > 0.5f)
                root.RowStyles[row].Height = height;
        }

        root.Layout += (_, _) => { Fit(1, 96); Fit(3, 116); };
        Fit(1, 96);
        Fit(3, 116);
        Height = Math.Min(Screen.FromControl(this).WorkingArea.Height, Height + 100);
    }

    private Control? stemsTitle;

    private void ToggleStems()
    {
        if (mixerLayout.Parent is not TableLayoutPanel root) return;
        var open = root.RowStyles[4].Height == 0;

        if (stemsTitle is null)
        {
            // O equalizador antigo sai do painel de stems; ele segue guardando os valores
            mixerLayout.Controls.Remove(globalEqualizerControl);
            stemsTitle = SkinTitle("STEMS");
            mixerLayout.Controls.Add(stemsTitle, 0, 0);
            mixerLayout.RowStyles[0].Height = 18;
        }

        mixerLayout.Visible = open;
        root.RowStyles[4].Height = open ? StemsHeight : 0;
        ResizeForPanel(open ? StemsHeight : -StemsHeight);
    }

    private void ToggleEq()
    {
        if (playlistContainer.Parent is not TableLayoutPanel root) return;
        var open = root.RowStyles[3].Height == 0;
        var width = root.ClientSize.Width - root.Padding.Horizontal;
        var height = open ? (int)(width / 275f * 116) : (int)root.RowStyles[3].Height;

        foreach (Control c in root.Controls)
            if (root.GetRow(c) is 2 or 3) c.Visible = open;

        root.RowStyles[2].Height = open ? 18 : 0;
        root.RowStyles[3].Height = open ? height : 0;
        ResizeForPanel(open ? height + 18 : -(height + 18));
    }

    private void ResizeForPanel(int delta)
    {
        var area = Screen.FromControl(this).WorkingArea;
        Height = Math.Min(area.Height, Height + delta);
        Top = Math.Max(area.Top, Math.Min(Top, area.Bottom - Height));
    }

    private sealed class WinampTop : Control
    {
        private readonly MainForm form;
        private readonly System.Windows.Forms.Timer timer = new() { Interval = 100 };
        private readonly Random random = new();
        private readonly int[] bars = new int[18];
        private int dragging; // 1 = volume, 2 = posicao
        private float seekRatio;
        private string pressed = "";

        private static readonly (string Id, RectangleF Area)[] Buttons =
        {
            ("prev", new(9, 72, 23, 18)), ("play", new(32, 72, 23, 18)),
            ("pause", new(55, 72, 23, 18)), ("stop", new(78, 72, 23, 18)),
            ("next", new(101, 72, 23, 18)), ("eject", new(130, 73, 22, 16)),
            ("STEMS", new(160, 73, 44, 16)), ("EQ", new(208, 73, 26, 16)),
            ("PL", new(238, 73, 28, 16))
        };
        private static readonly RectangleF VolumeArea = new(110, 40, 100, 9);
        private static readonly RectangleF SeekArea = new(9, 56, 257, 10);

        public WinampTop(MainForm owner)
        {
            form = owner;
            DoubleBuffered = true;
            ResizeRedraw = true;
            timer.Tick += (_, _) =>
            {
                var playing = form.mixer?.PlaybackState == PlaybackState.Playing;
                for (var i = 0; i < bars.Length; i++)
                    bars[i] = playing ? random.Next(2, 17) : Math.Max(0, bars[i] - 2);
                Invalidate();
            };
            timer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) timer.Dispose();
            base.Dispose(disposing);
        }

        private float Zoom => Math.Max(0.1f, Width / 275f);

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.ScaleTransform(Zoom, Zoom);
            g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
            g.Clear(Color.FromArgb(56, 56, 86));

            var mixer = form.mixer;
            var time = mixer?.CurrentTime ?? TimeSpan.Zero;
            var total = mixer?.Duration ?? TimeSpan.Zero;

            // Visor esquerdo
            Sunken(g, new(9, 2, 96, 49));
            using var big = new Font("Consolas", 19, FontStyle.Bold, GraphicsUnit.Pixel);
            var playlistPixels = form.playlistListBox.Font.SizeInPoints * DeviceDpi / 72f;
            using var small = new Font("Tahoma", playlistPixels / Zoom, FontStyle.Bold, GraphicsUnit.Pixel);
            using var green = new SolidBrush(Color.FromArgb(0, 232, 0));
            using var yellow = new SolidBrush(Color.FromArgb(214, 200, 60));
            g.DrawString($"{(int)time.TotalMinutes:00}:{time.Seconds:00}", big, green, 42, 5);
            var state = mixer?.PlaybackState ?? PlaybackState.Stopped;
            g.DrawString(state == PlaybackState.Playing ? "▶" : state == PlaybackState.Paused ? "❚❚" : "■",
                small, green, 22, 11);
            for (var i = 0; i < bars.Length; i++)
                for (var y = 0; y < bars[i]; y += 2)
                    g.FillRectangle(y > 10 ? yellow : green, 20 + i * 4.4f, 46 - y, 3, 1);

            // Titulo e informacoes
            Sunken(g, new(110, 2, 156, 14));
            using var format = new StringFormat(StringFormatFlags.NoWrap)
                { Trimming = StringTrimming.EllipsisCharacter };
            var title = total > TimeSpan.Zero
                ? $"{form.fileLabel.Text} ({(int)total.TotalMinutes}:{total.Seconds:00})"
                : form.fileLabel.Text;
            g.DrawString(title, small, green, new RectangleF(112, 4, 152, 11), format);
            g.DrawString(form.statusLabel.Text, small, Brushes.Gainsboro,
                new RectangleF(110, 22, 156, 11), format);

            // Volume
            var volume = Math.Clamp(mixer?.MasterVolume ?? 1f, 0f, 1f);
            using (var track = new SolidBrush(Color.FromArgb((int)(60 + 180 * volume), 150, 20)))
                g.FillRectangle(track, VolumeArea.X, VolumeArea.Y + 2, VolumeArea.Width, 5);
            Raised(g, new(VolumeArea.X + volume * (VolumeArea.Width - 14), 39, 14, 11), false);
            g.DrawString($"VOL {volume * 100:0}%", small, Brushes.Gainsboro, 217, 40);

            // Barra de posicao
            Sunken(g, SeekArea);
            var ratio = dragging == 2 ? seekRatio
                : total > TimeSpan.Zero ? (float)(time / total) : 0f;
            var thumb = new RectangleF(SeekArea.X + Math.Clamp(ratio, 0, 1) * (SeekArea.Width - 29), 56, 29, 10);
            using (var gold = new SolidBrush(Color.FromArgb(214, 190, 120)))
                g.FillRectangle(gold, thumb);
            ControlPaint.DrawBorder3D(g, Rectangle.Round(thumb), Border3DStyle.Raised);

            foreach (var (id, area) in Buttons)
            {
                // Estes sao cobertos por botoes reais; nao desenhar por baixo
                if (id is "STEMS" or "EQ" or "PL" or "STEMS / EQ") continue;
                Raised(g, area, pressed == id);
                DrawIcon(g, small, id, area);
            }
        }

        private static void Sunken(Graphics g, RectangleF r)
        {
            g.FillRectangle(Brushes.Black, r);
            using var dark = new Pen(Color.FromArgb(20, 20, 34), 1);
            using var light = new Pen(Color.FromArgb(130, 130, 165), 1);
            g.DrawLine(dark, r.Left, r.Top, r.Right, r.Top);
            g.DrawLine(dark, r.Left, r.Top, r.Left, r.Bottom);
            g.DrawLine(light, r.Left, r.Bottom, r.Right, r.Bottom);
            g.DrawLine(light, r.Right, r.Top, r.Right, r.Bottom);
        }

        private static void Raised(Graphics g, RectangleF r, bool down)
        {
            using var fill = new LinearGradientBrush(r,
                down ? Color.FromArgb(130, 136, 150) : Color.FromArgb(225, 230, 238),
                Color.FromArgb(145, 152, 170), LinearGradientMode.Vertical);
            g.FillRectangle(fill, r);
            using var light = new Pen(down ? Color.FromArgb(30, 30, 45) : Color.White, 1);
            using var dark = new Pen(down ? Color.White : Color.FromArgb(30, 30, 45), 1);
            g.DrawLine(light, r.Left, r.Top, r.Right, r.Top);
            g.DrawLine(light, r.Left, r.Top, r.Left, r.Bottom);
            g.DrawLine(dark, r.Left, r.Bottom, r.Right, r.Bottom);
            g.DrawLine(dark, r.Right, r.Top, r.Right, r.Bottom);
        }

        private static void DrawIcon(Graphics g, Font font, string id, RectangleF r)
        {
            var x = r.X + r.Width / 2;
            var y = r.Y + r.Height / 2;
            var ink = Brushes.Black;
            void Triangle(float left, int direction)
            {
                var start = direction > 0 ? left : left + 6;
                g.FillPolygon(ink, new PointF[]
                    { new(start, y - 4), new(start + 6 * direction, y), new(start, y + 4) });
            }

            switch (id)
            {
                case "prev": g.FillRectangle(ink, x - 6, y - 4, 2, 8); Triangle(x - 4, -1); Triangle(x + 1, -1); break;
                case "play": Triangle(x - 3, 1); break;
                case "pause": g.FillRectangle(ink, x - 4, y - 4, 3, 8); g.FillRectangle(ink, x + 1, y - 4, 3, 8); break;
                case "stop": g.FillRectangle(ink, x - 4, y - 4, 8, 8); break;
                case "next": Triangle(x - 7, 1); Triangle(x - 2, 1); g.FillRectangle(ink, x + 4, y - 4, 2, 8); break;
                case "eject":
                    g.FillPolygon(ink, new PointF[] { new(x - 5, y + 1), new(x, y - 4), new(x + 5, y + 1) });
                    g.FillRectangle(ink, x - 5, y + 3, 10, 2);
                    break;
                default:
                    using (var format = new StringFormat
                        { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                        g.DrawString(id, font, ink, r, format);
                    break;
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            var point = new PointF(e.X / Zoom, e.Y / Zoom);
            if (VolumeArea.Contains(point) && form.mixer is not null) dragging = 1;
            else if (SeekArea.Contains(point) && form.mixer is not null) dragging = 2;
            else pressed = Buttons.FirstOrDefault(b => b.Area.Contains(point)).Id ?? "";
            Drag(point.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Drag(e.X / Zoom);
        }

        private void Drag(float x)
        {
            if (dragging == 1)
            {
                var value = Math.Clamp((x - VolumeArea.X - 7) / (VolumeArea.Width - 14), 0f, 1f);
                form.controller.SetMasterVolume(value);
                if (form.masterChannel is not null) form.masterChannel.Volume = value;
                form.MarkProjectDirty();
            }
            else if (dragging == 2)
            {
                seekRatio = Math.Clamp((x - SeekArea.X - 14) / (SeekArea.Width - 29), 0f, 1f);
            }
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (dragging == 2 && form.mixer is { } mixer)
            {
                mixer.Seek(mixer.Duration * seekRatio);
                form.UpdatePlaybackPosition();
            }
            var id = pressed;
            pressed = "";
            dragging = 0;
            Invalidate();

            var point = new PointF(e.X / Zoom, e.Y / Zoom);
            if (!Buttons.Any(b => b.Id == id && b.Area.Contains(point))) return;
            switch (id)
            {
                case "prev": form.PreviousButton_Click(this, EventArgs.Empty); break;
                case "play" when form.playButton.Enabled: form.PlayButton_Click(this, EventArgs.Empty); break;
                case "pause" when form.pauseButton.Enabled: form.PauseButton_Click(this, EventArgs.Empty); break;
                case "stop" when form.stopButton.Enabled: form.StopButton_Click(this, EventArgs.Empty); break;
                case "next": form.NextButton_Click(this, EventArgs.Empty); break;
                case "eject": form.openProjectMenu.PerformClick(); break;
                case "STEMS": form.ToggleStems(); break;
                case "EQ": form.ToggleEq(); break;
                case "PL": form.playlistContainer.Visible = !form.playlistContainer.Visible; break;
            }
        }
    }
}
