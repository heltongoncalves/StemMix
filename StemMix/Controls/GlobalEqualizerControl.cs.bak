using System.ComponentModel;
using ScottPlot.WinForms;

namespace StemMix.Controls;

public sealed class GlobalEqualizerControl : UserControl
{
    private static readonly int[] Frequencies = { 60, 170, 310, 600, 1000, 3000, 6000, 12000, 14000, 16000 };
    private static readonly string[] PresetNames = { "Personalizado", "Flat", "Bass Boost", "Vocal", "Rock" };
    private static readonly Color PanelColor = Color.FromArgb(22, 29, 41);
    private static readonly Color AccentColor = Color.FromArgb(34, 213, 112);

    private readonly TrackBar preampSlider;
    private readonly TrackBar[] bandSliders = new TrackBar[Frequencies.Length];
    private readonly Label preampValue;
    private readonly Label[] bandValues = new Label[Frequencies.Length];
    private readonly FormsPlot responsePlot;
    private readonly Button powerButton;
    private readonly Button minimizeButton;
    private readonly ComboBox presetPicker;
    private readonly Control body;
    private bool updating;
    private bool isEnabled = true;
    private bool isMinimized;

    public GlobalEqualizerControl()
    {
        BackColor = PanelColor;
        ForeColor = Color.FromArgb(224, 232, 243);
        Padding = new Padding(0);
        Height = 215;
        MinimumSize = new Size(0, 31);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = PanelColor,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 31));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var header = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(14, 19, 27),
            Padding = new Padding(10, 0, 6, 0),
            Margin = new Padding(0)
        };
        header.Controls.Add(new Label
        {
            Text = "EQUALIZER",
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(174, 190, 210),
            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter
        });
        minimizeButton = CreateButton("−", 34);
        minimizeButton.Dock = DockStyle.Right;
        minimizeButton.Click += (_, _) => IsMinimized = !IsMinimized;
        header.Controls.Add(minimizeButton);
        layout.Controls.Add(header, 0, 0);

        body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = PanelColor,
            Padding = new Padding(10, 7, 10, 5),
            Margin = new Padding(0)
        };
        ((TableLayoutPanel)body).RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        ((TableLayoutPanel)body).RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var previewRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = PanelColor,
            Margin = new Padding(0)
        };
        previewRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        previewRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 280));
        responsePlot = CreateResponsePlot();
        previewRow.Controls.Add(responsePlot, 0, 0);

        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = PanelColor,
            Padding = new Padding(7, 3, 0, 0),
            Margin = new Padding(0)
        };
        powerButton = CreateButton("ON", 82);
        powerButton.ForeColor = AccentColor;
        powerButton.Click += (_, _) =>
        {
            IsEnabled = !IsEnabled;
            GainChanged?.Invoke(this, EventArgs.Empty);
        };
        presetPicker = new ComboBox
        {
            Width = 140,
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(14, 19, 27),
            ForeColor = Color.FromArgb(220, 230, 242),
            Font = new Font("Segoe UI", 8F),
            Margin = new Padding(2, 4, 2, 2)
        };
        presetPicker.Items.AddRange(PresetNames);
        presetPicker.SelectedIndex = 0;
        presetPicker.SelectedIndexChanged += PresetPicker_SelectedIndexChanged;
        var flatButton = CreateButton("FLAT", 82);
        flatButton.Click += (_, _) =>
        {
            SetStateCore(0, new float[Frequencies.Length], IsEnabled, 1);
            GainChanged?.Invoke(this, EventArgs.Empty);
        };
        actions.Controls.Add(powerButton);
        actions.Controls.Add(presetPicker);
        actions.Controls.Add(flatButton);
        previewRow.Controls.Add(actions, 1, 0);
        ((TableLayoutPanel)body).Controls.Add(previewRow, 0, 0);

        var bands = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = Frequencies.Length + 1,
            RowCount = 1,
            BackColor = PanelColor,
            Margin = new Padding(0)
        };
        for (var column = 0; column <= Frequencies.Length; column++)
        {
            bands.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / (Frequencies.Length + 1)));
        }

        (preampSlider, preampValue) = AddBand(bands, 0, "PREAMP");
        for (var index = 0; index < Frequencies.Length; index++)
        {
            var label = Frequencies[index] >= 1000
                ? $"{Frequencies[index] / 1000}k"
                : Frequencies[index].ToString();
            (bandSliders[index], bandValues[index]) = AddBand(bands, index + 1, label);
        }

        ((TableLayoutPanel)body).Controls.Add(bands, 0, 1);
        layout.Controls.Add(body, 0, 1);
        Controls.Add(layout);

        preampSlider.Scroll += GainSlider_Scroll;
        foreach (var slider in bandSliders)
        {
            slider.Scroll += GainSlider_Scroll;
        }
        UpdateValueLabels();
        UpdateResponsePlot();
    }

    public event EventHandler? GainChanged;
    public event EventHandler? MinimizedChanged;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float PreampGainDb => preampSlider.Value - 12;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public float[] GainsDb => bandSliders.Select(slider => (float)(slider.Value - 12)).ToArray();

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsEnabled
    {
        get => isEnabled;
        set
        {
            isEnabled = value;
            powerButton.Text = value ? "ON" : "OFF";
            powerButton.ForeColor = value ? AccentColor : Color.FromArgb(139, 154, 177);
            UpdateResponsePlot();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsMinimized
    {
        get => isMinimized;
        set
        {
            if (isMinimized == value)
            {
                return;
            }

            isMinimized = value;
            body.Visible = !value;
            minimizeButton.Text = value ? "+" : "−";
            Height = value ? 31 : 215;
            MinimizedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void SetState(float preamp, IReadOnlyList<float> gains, bool enabled)
    {
        SetStateCore(preamp, gains, enabled, 0);
    }

    private void SetStateCore(float preamp, IReadOnlyList<float> gains, bool enabled, int presetIndex)
    {
        if (gains.Count != Frequencies.Length)
        {
            throw new ArgumentException($"O EQ requer {Frequencies.Length} bandas.", nameof(gains));
        }

        updating = true;
        preampSlider.Value = GainToSlider(preamp);
        for (var index = 0; index < bandSliders.Length; index++)
        {
            bandSliders[index].Value = GainToSlider(gains[index]);
        }

        IsEnabled = enabled;
        presetPicker.SelectedIndex = presetIndex;
        UpdateValueLabels();
        UpdateResponsePlot();
        updating = false;
    }

    private (TrackBar Slider, Label Value) AddBand(TableLayoutPanel layout, int column, string title)
    {
        var band = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = PanelColor,
            Padding = new Padding(1, 0, 1, 0),
            Margin = new Padding(0)
        };
        band.RowStyles.Add(new RowStyle(SizeType.Absolute, 17));
        band.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        band.RowStyles.Add(new RowStyle(SizeType.Absolute, 16));
        var value = new Label
        {
            Dock = DockStyle.Fill,
            ForeColor = AccentColor,
            Font = new Font("Segoe UI", 7.5F),
            TextAlign = ContentAlignment.MiddleCenter
        };
        var slider = new TrackBar
        {
            Minimum = 0,
            Maximum = 24,
            Value = 12,
            TickFrequency = 6,
            TickStyle = TickStyle.Both,
            Orientation = Orientation.Vertical,
            Dock = DockStyle.Fill,
            BackColor = PanelColor,
            Margin = new Padding(0)
        };
        var titleLabel = new Label
        {
            Text = title,
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(168, 183, 202),
            Font = new Font("Segoe UI", 7F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter
        };
        band.Controls.Add(value, 0, 0);
        band.Controls.Add(slider, 0, 1);
        band.Controls.Add(titleLabel, 0, 2);
        layout.Controls.Add(band, column, 0);
        return (slider, value);
    }

    private void GainSlider_Scroll(object? sender, EventArgs e)
    {
        UpdateValueLabels();
        UpdateResponsePlot();
        if (!updating)
        {
            presetPicker.SelectedIndex = 0;
            GainChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void PresetPicker_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (updating || presetPicker.SelectedIndex <= 0)
        {
            return;
        }

        var gains = presetPicker.SelectedIndex switch
        {
            2 => new[] { 6, 5, 4, 2, 0, -1, 0, 1, 2, 2 },
            3 => new[] { -2, -1, 0, 1, 4, 5, 3, 1, 0, -1 },
            4 => new[] { 4, 3, 1, -1, 0, 2, 4, 5, 4, 3 },
            _ => new int[Frequencies.Length]
        };
        SetStateCore(0, gains.Select(value => (float)value).ToArray(), IsEnabled, presetPicker.SelectedIndex);
        GainChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateValueLabels()
    {
        preampValue.Text = FormatGain(PreampGainDb);
        for (var index = 0; index < bandValues.Length; index++)
        {
            bandValues[index].Text = FormatGain(GainsDb[index]);
        }
    }

    private void UpdateResponsePlot()
    {
        var gains = IsEnabled ? GainsDb.Select(gain => gain + PreampGainDb).ToArray() : new float[Frequencies.Length];
        var xs = Enumerable.Range(0, 91).Select(index => index / 10.0).ToArray();
        var ys = xs.Select(x =>
        {
            var lowerBand = Math.Min((int)x, Frequencies.Length - 2);
            var fraction = x - lowerBand;
            return gains[lowerBand] + (gains[lowerBand + 1] - gains[lowerBand]) * fraction;
        }).ToArray();

        var plot = responsePlot.Plot;
        plot.Clear();
        var curve = plot.Add.Scatter(xs, ys);
        curve.Color = ScottPlot.Color.FromHex("#22D572");
        curve.LineWidth = 2;
        curve.MarkerSize = 0;
        plot.FigureBackground.Color = ScottPlot.Color.FromHex("#0B1017");
        plot.DataBackground.Color = ScottPlot.Color.FromHex("#0B1017");
        plot.Grid.MajorLineColor = ScottPlot.Color.FromHex("#253343");
        plot.Axes.Color(ScottPlot.Color.FromHex("#718096"));
        plot.Axes.SetLimits(0, 9, -14, 14);
        plot.Axes.Margins(0, 0);
        responsePlot.Refresh();
    }

    private static FormsPlot CreateResponsePlot() => new()
    {
        Dock = DockStyle.Fill,
        Margin = new Padding(0),
        BackColor = Color.FromArgb(11, 16, 23)
    };

    private static Button CreateButton(string text, int width) => new()
    {
        Text = text,
        Width = width,
        Height = 27,
        FlatStyle = FlatStyle.Flat,
        BackColor = Color.FromArgb(38, 49, 67),
        ForeColor = Color.FromArgb(213, 223, 237),
        Font = new Font("Segoe UI", 8F, FontStyle.Bold),
        Cursor = Cursors.Hand,
        UseVisualStyleBackColor = false,
        Margin = new Padding(2)
    };

    private static int GainToSlider(float gain) =>
        Math.Clamp((int)Math.Round(gain + 12), 0, 24);

    private static string FormatGain(float gain) =>
        gain > 0 ? $"+{gain:0} dB" : $"{gain:0} dB";
}
