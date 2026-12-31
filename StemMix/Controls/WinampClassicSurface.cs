using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace StemMix.Controls;

internal static class WinampClassicSurface
{
    private static readonly Color Background = Color.FromArgb(45, 45, 45);
    private static readonly Color Panel = Color.FromArgb(35, 35, 35);
    private static readonly Color PanelDark = Color.FromArgb(16, 16, 16);
    private static readonly Color PlaylistBackground = Color.FromArgb(12, 12, 12);
    private static readonly Color PlaylistText = Color.FromArgb(184, 211, 245);
    private static readonly Color Accent = Color.FromArgb(0, 255, 0);
    private static readonly Font UiFont = new("Tahoma", 8.25F, FontStyle.Regular);
    private static readonly Font DisplayFont = new("Consolas", 9.5F, FontStyle.Bold);
    private static readonly Regex DurationAtEnd =
        new(@"\s+(\d{1,2}:\d{2})$", RegexOptions.Compiled);

    public static void Apply(Control root)
    {
        ArgumentNullException.ThrowIfNull(root);
        ApplyControl(root);
    }

    private static void ApplyControl(Control control)
    {
        switch (control)
        {
            case MenuStrip menu:
                menu.Renderer = new ToolStripProfessionalRenderer(new ClassicColorTable());
                menu.BackColor = PanelDark;
                menu.ForeColor = Color.Gainsboro;
                menu.Font = UiFont;
                foreach (ToolStripItem item in menu.Items)
                {
                    ApplyMenuItem(item);
                }
                break;

            case TabControl tabs:
                ConfigureTabs(tabs);
                break;

            case ListBox list:
                ConfigurePlaylist(list);
                break;

            case Button button:
                ConfigureButton(button);
                break;

            case ComboBox combo:
                combo.BackColor = PanelDark;
                combo.ForeColor = Color.Gainsboro;
                combo.FlatStyle = FlatStyle.Flat;
                combo.Font = UiFont;
                break;

            case TableLayoutPanel:
            case FlowLayoutPanel:
            case System.Windows.Forms.Panel:
                control.BackColor = Panel;
                break;

            default:
                if (control is not Form &&
                    control is not Label &&
                    control is not TrackBar &&
                    control is not MixerChannelControl &&
                    control is not WaveformPreviewControl &&
                    control is not GlobalEqualizerControl)
                {
                    control.BackColor = Panel;
                }
                break;
        }

        if (control is not MenuStrip)
        {
            foreach (Control child in control.Controls)
            {
                ApplyControl(child);
            }
        }
    }

    private static void ConfigureTabs(TabControl tabs)
    {
        tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
        tabs.SizeMode = TabSizeMode.Fixed;
        tabs.ItemSize = new Size(82, 25);
        tabs.BackColor = PanelDark;
        tabs.DrawItem -= DrawTab;
        tabs.DrawItem += DrawTab;
    }

    private static void DrawTab(object? sender, DrawItemEventArgs e)
    {
        if (sender is not TabControl tabs ||
            e.Index < 0 ||
            e.Index >= tabs.TabPages.Count)
        {
            return;
        }

        var selected = (e.State & DrawItemState.Selected) != 0;
        var bounds = e.Bounds;
        var fill = selected
            ? Color.FromArgb(205, 205, 205)
            : Color.FromArgb(115, 115, 115);
        var text = selected ? Color.Black : Color.FromArgb(235, 235, 235);

        using (var brush = new SolidBrush(fill))
        using (var border = new Pen(Color.FromArgb(25, 25, 25)))
        {
            e.Graphics.FillRectangle(brush, bounds);
            e.Graphics.DrawRectangle(
                border,
                bounds.X,
                bounds.Y,
                Math.Max(0, bounds.Width - 1),
                Math.Max(0, bounds.Height - 1));
        }

        TextRenderer.DrawText(
            e.Graphics,
            tabs.TabPages[e.Index].Text,
            UiFont,
            bounds,
            text,
            TextFormatFlags.HorizontalCenter |
            TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis);
    }

    private static void ConfigurePlaylist(ListBox list)
    {
        list.BackColor = PlaylistBackground;
        list.ForeColor = PlaylistText;
        list.Font = DisplayFont;
        list.BorderStyle = BorderStyle.FixedSingle;
        list.IntegralHeight = false;
    }

    private static void ConfigureButton(Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = Color.FromArgb(105, 105, 105);
        button.FlatAppearance.BorderSize = 1;
        button.BackColor = Color.FromArgb(58, 58, 58);
        button.ForeColor = Color.Gainsboro;
        button.Font = UiFont;
        button.UseVisualStyleBackColor = false;
    }

    private static void ApplyMenuItem(ToolStripItem item)
    {
        item.BackColor = PanelDark;
        item.ForeColor = Color.Gainsboro;
        item.Font = UiFont;

        if (item is ToolStripMenuItem menuItem)
        {
            foreach (ToolStripItem child in menuItem.DropDownItems)
            {
                ApplyMenuItem(child);
            }
        }
    }

    private sealed class ClassicColorTable : ProfessionalColorTable
    {
        public override Color MenuBorder => Color.FromArgb(90, 90, 90);
        public override Color MenuItemBorder => Color.FromArgb(0, 130, 40);
        public override Color MenuItemSelected => Color.FromArgb(52, 52, 52);
        public override Color MenuItemSelectedGradientBegin => Color.FromArgb(52, 52, 52);
        public override Color MenuItemSelectedGradientEnd => Color.FromArgb(52, 52, 52);
        public override Color MenuStripGradientBegin => PanelDark;
        public override Color MenuStripGradientEnd => PanelDark;
        public override Color ToolStripDropDownBackground => Color.FromArgb(24, 24, 24);
        public override Color ImageMarginGradientBegin => Color.FromArgb(24, 24, 24);
        public override Color ImageMarginGradientMiddle => Color.FromArgb(24, 24, 24);
        public override Color ImageMarginGradientEnd => Color.FromArgb(24, 24, 24);
    }
}
