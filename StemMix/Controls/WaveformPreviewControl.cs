using System.ComponentModel;
using NAudio.Wave;

namespace StemMix.Controls;

public sealed class WaveformSeekEventArgs(TimeSpan position) : EventArgs
{
    public TimeSpan Position { get; } = position;
}

public sealed class WaveformPreviewControl : Control
{
    private float[] leftPeaks = Array.Empty<float>();
    private float[] rightPeaks = Array.Empty<float>();
    private TimeSpan duration;
    private TimeSpan position;
    private bool isDragging;

    public WaveformPreviewControl()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.FromArgb(11, 16, 23);
        ForeColor = Color.FromArgb(214, 224, 237);
        Height = 50;
        Dock = DockStyle.Fill;
        Cursor = Cursors.Hand;
        TabStop = true;
    }

    public event EventHandler<WaveformSeekEventArgs>? SeekRequested;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TimeSpan Duration
    {
        get => duration;
        private set
        {
            duration = value;
            Invalidate();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TimeSpan Position
    {
        get => position;
        set
        {
            if (isDragging)
            {
                return;
            }

            position = ClampPosition(value);
            Invalidate();
        }
    }

    public async Task LoadWaveformAsync(string filePath, CancellationToken cancellationToken)
    {
        var data = await Task.Run(
            () => ReadPeaks(filePath, cancellationToken),
            cancellationToken);
        leftPeaks = data.Left;
        rightPeaks = data.Right;
        Duration = data.Duration;
        position = TimeSpan.Zero;
        Invalidate();
    }

    public void Clear()
    {
        leftPeaks = Array.Empty<float>();
        rightPeaks = Array.Empty<float>();
        duration = TimeSpan.Zero;
        position = TimeSpan.Zero;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var graphics = e.Graphics;
        graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        graphics.Clear(BackColor);

        var area = new Rectangle(8, 5, Math.Max(1, Width - 16), Math.Max(1, Height - 10));
        using (var border = new Pen(Color.FromArgb(43, 58, 76)))
        {
            graphics.DrawRectangle(border, area);
        }

        if (leftPeaks.Length == 0 || duration <= TimeSpan.Zero)
        {
            TextRenderer.DrawText(graphics, "Importe um audio para ver a forma de onda",
                Font, area, Color.FromArgb(113, 130, 151),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        var centerY = area.Top + area.Height / 2;
        using (var gridPen = new Pen(Color.FromArgb(37, 49, 65)))
        using (var centerPen = new Pen(Color.FromArgb(70, 85, 104)))
        {
            for (var marker = 1; marker < 4; marker++)
            {
                var x = area.Left + area.Width * marker / 4;
                graphics.DrawLine(gridPen, x, area.Top + 2, x, area.Bottom - 2);
            }
            graphics.DrawLine(centerPen, area.Left + 1, centerY, area.Right - 1, centerY);
        }

        using var leftPen = new Pen(Color.FromArgb(53, 190, 213), 1.4F);
        using var rightPen = new Pen(Color.FromArgb(225, 101, 111), 1.4F);
        var waveformHeight = Math.Max(1, area.Height / 2 - 3);
        var drawWidth = Math.Max(1, area.Width - 2);
        for (var xOffset = 0; xOffset < drawWidth; xOffset++)
        {
            var peakIndex = Math.Min(leftPeaks.Length - 1,
                (int)((long)xOffset * leftPeaks.Length / drawWidth));
            var upperHeight = Math.Max(1, (int)Math.Round(leftPeaks[peakIndex] * waveformHeight));
            var lowerHeight = Math.Max(1, (int)Math.Round(rightPeaks[peakIndex] * waveformHeight));
            var x = area.Left + 1 + xOffset;
            graphics.DrawLine(leftPen, x, centerY - 1, x, centerY - upperHeight);
            graphics.DrawLine(rightPen, x, centerY + 1, x, centerY + lowerHeight);
        }

        var playheadX = area.Left + (int)Math.Round(
            Math.Clamp(position.TotalSeconds / duration.TotalSeconds, 0.0, 1.0) * drawWidth);
        using var playheadPen = new Pen(Color.FromArgb(243, 246, 250), 2F);
        graphics.DrawLine(playheadPen, playheadX, area.Top + 1, playheadX, area.Bottom - 1);
        using var playheadBrush = new SolidBrush(Color.FromArgb(243, 246, 250));
        graphics.FillPolygon(playheadBrush, new[]
        {
            new Point(playheadX - 5, area.Top + 1),
            new Point(playheadX + 5, area.Top + 1),
            new Point(playheadX, area.Top + 7)
        });
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || duration <= TimeSpan.Zero)
        {
            return;
        }

        Focus();
        isDragging = true;
        UpdatePositionFromPointer(e.X);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (isDragging)
        {
            UpdatePositionFromPointer(e.X);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!isDragging)
        {
            return;
        }

        UpdatePositionFromPointer(e.X);
        isDragging = false;
        SeekRequested?.Invoke(this, new WaveformSeekEventArgs(position));
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (duration <= TimeSpan.Zero || e.KeyCode is not (Keys.Left or Keys.Right))
        {
            return;
        }

        var offset = e.KeyCode == Keys.Right ? TimeSpan.FromSeconds(5) : TimeSpan.FromSeconds(-5);
        position = ClampPosition(position + offset);
        SeekRequested?.Invoke(this, new WaveformSeekEventArgs(position));
        Invalidate();
        e.Handled = true;
    }

    private void UpdatePositionFromPointer(int pointerX)
    {
        var left = 9;
        var width = Math.Max(1, ClientSize.Width - 18);
        var ratio = Math.Clamp((pointerX - left) / (double)width, 0.0, 1.0);
        position = TimeSpan.FromTicks((long)(duration.Ticks * ratio));
        Invalidate();
    }

    private TimeSpan ClampPosition(TimeSpan value) =>
        value < TimeSpan.Zero ? TimeSpan.Zero : value > duration ? duration : value;

    private static WaveformData ReadPeaks(string filePath, CancellationToken cancellationToken)
    {
        using var reader = new AudioFileReader(filePath);
        var channels = reader.WaveFormat.Channels;
        var totalFrames = Math.Max(1L,
            (long)(reader.TotalTime.TotalSeconds * reader.WaveFormat.SampleRate));
        var bucketCount = Math.Clamp((int)(reader.TotalTime.TotalSeconds * 24), 800, 6000);
        var framesPerBucket = Math.Max(1L, (totalFrames + bucketCount - 1) / bucketCount);
        var left = new float[bucketCount];
        var right = new float[bucketCount];
        var bufferSize = 8192 - 8192 % channels;
        var buffer = new float[bufferSize];
        var bucket = 0;
        long framesInBucket = 0;
        var peakLeft = 0.0f;
        var peakRight = 0.0f;

        while (bucket < bucketCount)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var read = reader.Read(buffer, 0, buffer.Length);
            if (read == 0)
            {
                break;
            }

            for (var sample = 0; sample + channels <= read && bucket < bucketCount; sample += channels)
            {
                peakLeft = Math.Max(peakLeft, Math.Abs(buffer[sample]));
                peakRight = Math.Max(peakRight,
                    channels > 1 ? Math.Abs(buffer[sample + 1]) : Math.Abs(buffer[sample]));
                framesInBucket++;

                if (framesInBucket >= framesPerBucket)
                {
                    left[bucket] = peakLeft;
                    right[bucket] = peakRight;
                    bucket++;
                    framesInBucket = 0;
                    peakLeft = 0.0f;
                    peakRight = 0.0f;
                }
            }
        }

        if (bucket < bucketCount && framesInBucket > 0)
        {
            left[bucket] = peakLeft;
            right[bucket] = peakRight;
        }

        return new WaveformData(left, right, reader.TotalTime);
    }

    private sealed record WaveformData(float[] Left, float[] Right, TimeSpan Duration);
}
