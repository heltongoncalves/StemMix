using System.ComponentModel;

namespace StemMix.Controls;

public sealed class MixerChannelControl : Control
{
    private int FaderTop => ScaleY(90);
    private int FaderBottom => ScaleY(252);
    private float volume = 1.0f;
    private float peakLevel;
    private bool isDragging;

    public MixerChannelControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.FromArgb(29, 37, 51);
        ForeColor = Color.FromArgb(228, 235, 246);
        Size = new Size(112, 320);
        Margin = new Padding(3, 6, 3, 6);
        TabStop = true;
    }

    public event EventHandler? VolumeChanged;
    public event EventHandler? MuteChanged;
    public event EventHandler? SoloChanged;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string ChannelName { get; set; } = "TRACK";
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color AccentColor { get; set; } = Color.FromArgb(54, 190, 160);
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsMaster { get; set; }
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsMuted { get; set; }
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsSolo { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float Volume
    {
        get => volume;
        set
        {
            var newValue = Math.Clamp(value, 0.0f, 2.0f);
            if (Math.Abs(volume - newValue) < 0.001f)
            {
                return;
            }

            volume = newValue;
            Invalidate();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float PeakLevel
    {
        get => peakLevel;
        set
        {
            var newValue = Math.Clamp(value, 0.0f, 1.5f);
            if (Math.Abs(peakLevel - newValue) < 0.015f)
            {
                return;
            }

            peakLevel = newValue;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var graphics = e.Graphics;
        graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var card = ClientRectangle;
        card.Width -= 1;
        card.Height -= 1;

        using (var background = new SolidBrush(BackColor))
        using (var border = new Pen(Color.FromArgb(55, 67, 87)))
        using (var path = RoundedRectangle(card, 9))
        {
            graphics.FillPath(background, path);
            graphics.DrawPath(border, path);
        }

        using (var accent = new SolidBrush(AccentColor))
        {
            graphics.FillRectangle(accent, 1, 1, Width - 2, 4);
        }

        TextRenderer.DrawText(graphics, ChannelName.ToUpperInvariant(), Font,
            new Rectangle(ScaleX(8), ScaleY(15), Width - ScaleX(16), ScaleY(23)), ForeColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis);
        using var subtitleFont = new Font(Font.FontFamily, 7F, FontStyle.Bold);
        TextRenderer.DrawText(graphics, IsMaster ? "STEREO OUT" : "STEREO",
            subtitleFont,
            new Rectangle(ScaleX(8), ScaleY(39), Width - ScaleX(16), ScaleY(16)), Color.FromArgb(132, 149, 173),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        DrawMeter(graphics);
        DrawFader(graphics);
        DrawVolumeReadout(graphics);
        DrawButtons(graphics);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (FaderBounds.Contains(e.Location) ||
            e.Y >= FaderTop && e.Y <= FaderBottom &&
            e.X >= ScaleX(45) && e.X <= Width - ScaleX(10))
        {
            isDragging = true;
            UpdateVolumeFromPointer(e.Y);
            return;
        }

        if (!IsMaster && MuteBounds.Contains(e.Location))
        {
            IsMuted = !IsMuted;
            Invalidate();
            MuteChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (!IsMaster && SoloBounds.Contains(e.Location))
        {
            IsSolo = !IsSolo;
            Invalidate();
            SoloChanged?.Invoke(this, EventArgs.Empty);
        }
        else if (VolumeUpBounds.Contains(e.Location))
        {
            SetVolume(volume + 0.01f);
        }
        else if (VolumeDownBounds.Contains(e.Location))
        {
            SetVolume(volume - 0.01f);
        }
        else if (VolumeResetBounds.Contains(e.Location))
        {
            SetVolume(1.0f);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (isDragging)
        {
            UpdateVolumeFromPointer(e.Y);
        }
        else
        {
            Cursor = FaderBounds.InflateCopy(0, 8).Contains(e.Location) ||
                     MuteBounds.Contains(e.Location) || SoloBounds.Contains(e.Location) ||
                     VolumeUpBounds.Contains(e.Location) || VolumeDownBounds.Contains(e.Location) ||
                     VolumeResetBounds.Contains(e.Location)
                ? Cursors.Hand
                : Cursors.Default;
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        isDragging = false;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        SetVolume(volume + (e.Delta > 0 ? 0.05f : -0.05f));
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Up or Keys.Right)
        {
            SetVolume(volume + 0.05f);
            e.Handled = true;
        }
        else if (e.KeyCode is Keys.Down or Keys.Left)
        {
            SetVolume(volume - 0.05f);
            e.Handled = true;
        }
    }

    private Rectangle FaderBounds => new(ScaleX(48), FaderTop - ScaleY(9),
        Width - ScaleX(58), FaderBottom - FaderTop + ScaleY(18));
    private Rectangle MuteBounds => new(ScaleX(8), Height - ScaleY(91),
        (Width - ScaleX(24)) / 2, ScaleY(29));
    private Rectangle SoloBounds => new(MuteBounds.Right + ScaleX(8), MuteBounds.Y,
        (Width - ScaleX(24)) / 2, ScaleY(29));
    private Rectangle VolumeUpBounds => VolumeActionBounds(0);
    private Rectangle VolumeDownBounds => VolumeActionBounds(1);
    private Rectangle VolumeResetBounds => VolumeActionBounds(2);

    private void DrawMeter(Graphics graphics)
    {
        var meterX = ScaleX(12);
        var meterWidth = ScaleX(13);
        var segmentCount = 20;
        var gap = ScaleY(3);
        var areaHeight = FaderBottom - FaderTop;
        var segmentHeight = (areaHeight - (segmentCount - 1) * gap) / segmentCount;
        var activeCount = (int)Math.Round(Math.Min(peakLevel, 1.0f) * segmentCount);

        for (var index = 0; index < segmentCount; index++)
        {
            var y = FaderBottom - segmentHeight - index * (segmentHeight + gap);
            var threshold = (float)(index + 1) / segmentCount;
            var color = threshold > 0.88f
                ? Color.FromArgb(242, 92, 83)
                : threshold > 0.68f
                    ? Color.FromArgb(238, 187, 72)
                    : Color.FromArgb(65, 195, 139);
            using var brush = new SolidBrush(index < activeCount
                ? color
                : Color.FromArgb(43, 53, 68));
            graphics.FillRectangle(brush, meterX, y, meterWidth, segmentHeight);
        }
    }

    private void DrawFader(Graphics graphics)
    {
        var centerX = Width - ScaleX(31);
        using (var rail = new SolidBrush(Color.FromArgb(12, 17, 24)))
        using (var railBorder = new Pen(Color.FromArgb(62, 74, 91)))
        {
            graphics.FillRectangle(rail, centerX - ScaleX(3), FaderTop, ScaleX(6), FaderBottom - FaderTop);
            graphics.DrawRectangle(railBorder, centerX - ScaleX(3), FaderTop, ScaleX(6), FaderBottom - FaderTop);
        }

        var tickValues = new[] { 200, 150, 100, 50, 0 };
        foreach (var tick in tickValues)
        {
            var y = FaderTop + (int)Math.Round((200 - tick) / 200.0 * (FaderBottom - FaderTop));
            using var tickPen = new Pen(Color.FromArgb(93, 107, 126));
            graphics.DrawLine(tickPen, centerX - ScaleX(11), y, centerX - ScaleX(5), y);
            TextRenderer.DrawText(graphics, tick.ToString(), Font,
                new Rectangle(ScaleX(30), y - ScaleY(8), ScaleX(31), ScaleY(16)), Color.FromArgb(131, 147, 168),
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }

        var thumbY = VolumeToY(volume);
        var thumb = new Rectangle(centerX - ScaleX(17), thumbY - ScaleY(7), ScaleX(34), ScaleY(15));
        using (var thumbBrush = new SolidBrush(Color.FromArgb(194, 205, 218)))
        using (var thumbBorder = new Pen(Color.FromArgb(238, 243, 250)))
        using (var thumbAccent = new Pen(AccentColor, 2))
        {
            graphics.FillRectangle(thumbBrush, thumb);
            graphics.DrawRectangle(thumbBorder, thumb);
            graphics.DrawLine(thumbAccent, thumb.Left + ScaleX(4), thumbY, thumb.Right - ScaleX(4), thumbY);
        }
    }

    private void DrawVolumeReadout(Graphics graphics)
    {
        var text = $"{(int)Math.Round(volume * 100)}%";
        var bounds = new Rectangle(ScaleX(23), ScaleY(226), Width - ScaleX(46), ScaleY(28));
        using var background = new SolidBrush(Color.FromArgb(17, 23, 32));
        using var border = new Pen(Color.FromArgb(54, 67, 84));
        graphics.FillRectangle(background, bounds);
        graphics.DrawRectangle(border, bounds);
        using var valueFont = new Font(Font.FontFamily, 10F, FontStyle.Bold);
        TextRenderer.DrawText(graphics, text, valueFont,
            bounds, Color.FromArgb(232, 238, 247),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private void DrawButtons(Graphics graphics)
    {
        if (IsMaster)
        {
            TextRenderer.DrawText(graphics, "MASTER BUS", Font,
                new Rectangle(ScaleX(8), MuteBounds.Y, Width - ScaleX(16), ScaleY(27)),
                Color.FromArgb(136, 153, 177),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        else
        {
            DrawButton(graphics, MuteBounds, "MUTE", IsMuted,
                Color.FromArgb(190, 78, 76));
            DrawButton(graphics, SoloBounds, "SOLO", IsSolo,
                Color.FromArgb(196, 151, 59));
        }

        DrawButton(graphics, VolumeUpBounds, "+", false, Color.FromArgb(54, 130, 101));
        DrawButton(graphics, VolumeDownBounds, "-", false, Color.FromArgb(82, 91, 109));
        DrawButton(graphics, VolumeResetBounds, "100%", false, Color.FromArgb(43, 53, 68));
    }

    private static void DrawButton(Graphics graphics, Rectangle bounds, string text, bool active, Color activeColor)
    {
        var fill = active ? activeColor : Color.FromArgb(43, 53, 68);
        var border = active ? activeColor : Color.FromArgb(70, 83, 102);
        using var path = RoundedRectangle(bounds, 5);
        using var brush = new SolidBrush(fill);
        using var pen = new Pen(border);
        graphics.FillPath(brush, path);
        graphics.DrawPath(pen, path);
        using var buttonFont = new Font("Segoe UI", 6.5F, FontStyle.Bold);
        TextRenderer.DrawText(graphics, text, buttonFont,
            bounds, Color.FromArgb(241, 245, 250),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private void UpdateVolumeFromPointer(int pointerY)
    {
        var boundedY = Math.Clamp(pointerY, FaderTop, FaderBottom);
        SetVolume((FaderBottom - boundedY) / (float)(FaderBottom - FaderTop) * 2.0f);
    }

    private void SetVolume(float value)
    {
        var updated = Math.Clamp(value, 0.0f, 2.0f);
        if (Math.Abs(volume - updated) < 0.005f)
        {
            return;
        }

        volume = updated;
        Invalidate();
        VolumeChanged?.Invoke(this, EventArgs.Empty);
    }

    private int VolumeToY(float value) =>
        FaderBottom - (int)Math.Round(Math.Clamp(value, 0.0f, 2.0f) / 2.0f * (FaderBottom - FaderTop));

    private Rectangle VolumeActionBounds(int index)
    {
        var horizontalPadding = ScaleX(8);
        var gap = ScaleX(3);
        var width = (Width - horizontalPadding * 2 - gap * 2) / 3;
        var x = horizontalPadding + index * (width + gap);
        return new Rectangle(x, Height - ScaleY(54), width, ScaleY(30));
    }

    private int ScaleX(int value) => (int)Math.Round(value * Width / 124.0);
    private int ScaleY(int value) => (int)Math.Round(value * Height / 370.0);

    private static System.Drawing.Drawing2D.GraphicsPath RoundedRectangle(Rectangle bounds, int radius)
    {
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        var diameter = radius * 2;
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}

internal static class RectangleExtensions
{
    public static Rectangle InflateCopy(this Rectangle rectangle, int x, int y)
    {
        rectangle.Inflate(x, y);
        return rectangle;
    }
}
