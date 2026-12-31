using StemMix.Controls;

namespace StemMix;

internal static class WinampTheme
{
    public static readonly Color Background = Color.FromArgb(34, 34, 34);
    public static readonly Color Panel = Color.FromArgb(45, 45, 45);
    public static readonly Color PanelDark = Color.FromArgb(16, 16, 16);
    public static readonly Color Accent = Color.FromArgb(0, 255, 0);
    public static readonly Color Transport = Color.FromArgb(58, 58, 58);
    public static readonly Color TransportActive = Color.FromArgb(0, 105, 42);
    public static readonly Color Text = Color.FromArgb(220, 220, 220);
    public static readonly Color TextDim = Color.FromArgb(145, 145, 145);
    public static readonly Color Border = Color.FromArgb(105, 105, 105);

    private static readonly Font UiFont = new("Tahoma", 8.25F, FontStyle.Regular);
    private static readonly Font ButtonFont = new("Tahoma", 8.25F, FontStyle.Bold);
    private static readonly Font DisplayFont = new("Consolas", 10F, FontStyle.Bold);

    public static void Apply(Control root)
    {
        ArgumentNullException.ThrowIfNull(root);
        ApplyControl(root);
        WinampClassicSurface.Apply(root);
    }

    private static void ApplyControl(Control control)
    {
        control.Font = UiFont;
        control.ForeColor = Text;

        switch (control)
        {
            case Form:
                control.BackColor = Background;
                break;

            case MenuStrip menu:
                menu.BackColor = PanelDark;
                menu.ForeColor = Text;
                foreach (ToolStripItem item in menu.Items)
                {
                    ApplyMenuItem(item);
                }
                break;

            case TabControl:
                control.BackColor = Panel;
                break;

            case TabPage:
                control.BackColor = Panel;
                break;

            case ListBox list:
                list.BackColor = PanelDark;
                list.ForeColor = Accent;
                list.Font = DisplayFont;
                break;

            case ComboBox combo:
                combo.BackColor = PanelDark;
                combo.ForeColor = Text;
                combo.FlatStyle = FlatStyle.Flat;
                break;

            case Button button:
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderColor = Border;
                button.FlatAppearance.BorderSize = 1;
                button.BackColor = Transport;
                button.ForeColor = Text;
                button.Font = ButtonFont;
                button.UseVisualStyleBackColor = false;

                if (button.Text == "▶")
                {
                    button.BackColor = TransportActive;
                    button.ForeColor = Accent;
                }
                break;

            case Label label:
                label.ForeColor = Text;

                if (label.Text == "StemMix")
                {
                    label.ForeColor = Accent;
                }
                else if (label.Text == "S")
                {
                    label.BackColor = Accent;
                    label.ForeColor = Color.Black;
                }
                else if (label.Text.Contains(':') ||
                         label.Text == "Pronto" ||
                         label.Text == "Separado e salvo")
                {
                    label.ForeColor = Accent;
                    label.Font = DisplayFont;
                }
                break;

            case TrackBar:
                control.BackColor = Panel;
                break;

            case MixerChannelControl channel:
                channel.BackColor = Panel;
                channel.ForeColor = Text;
                channel.AccentColor = Accent;
                break;

            case TableLayoutPanel:
            case FlowLayoutPanel:
            case System.Windows.Forms.Panel:
                control.BackColor = Panel;
                break;

            default:
                control.BackColor = Panel;
                break;
        }

        foreach (Control child in control.Controls)
        {
            ApplyControl(child);
        }
    }

    private static void ApplyMenuItem(ToolStripItem item)
    {
        item.BackColor = PanelDark;
        item.ForeColor = Text;
        item.Font = UiFont;

        if (item is ToolStripMenuItem menuItem)
        {
            foreach (ToolStripItem child in menuItem.DropDownItems)
            {
                ApplyMenuItem(child);
            }
        }
    }
}
