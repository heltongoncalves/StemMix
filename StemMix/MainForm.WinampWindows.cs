using System.Drawing;
using System.Windows.Forms;

namespace StemMix;

public partial class MainForm
{
    private Form? eqWindow;
    private Form? stemsWindow;

    private void DetachWinampWindows()
    {
        if (playlistContainer.Parent is not TableLayoutPanel old || old.Parent is not Control host) return;
        var top = old.Controls.OfType<WinampTop>().FirstOrDefault();
        var eq = old.Controls.OfType<WinampEqView>().FirstOrDefault();
        var footer = progressBar.Parent;
        if (top is null || eq is null || footer is null) return;

        SuspendLayout();
        var width = LogicalToDeviceUnits(550);
        var zoom = width / 275f;
        var height = (int)(96 * zoom);

        var root = SkinTable(1, 3);
        root.Padding = new Padding(4);
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));

        top.Dock = DockStyle.None;
        top.Anchor = AnchorStyles.Top;
        top.Size = new Size(width, height);
        root.Controls.Add(top, 0, 0);
        playlistContainer.Visible = true;
        root.Controls.Add(playlistContainer, 0, 1);
        root.Controls.Add(footer, 0, 2);

        eqWindow = CreateSkinWindow("StemMix Equalizer", new Size(width, (int)(116 * zoom)), false);
        eq.Visible = true;
        eq.Dock = DockStyle.Fill;
        eqWindow.Controls.Add(eq);

        stemsWindow = CreateSkinWindow("StemMix Stems",
            new Size(LogicalToDeviceUnits(820), LogicalToDeviceUnits(360)), true);
        mixerLayout.Visible = true;
        mixerLayout.Dock = DockStyle.Fill;
        stemsWindow.Controls.Add(mixerLayout);

        // Botoes reais sobre os desenhados no player
        void Overlay(string text, float x, float w, Action click)
        {
            var button = new Button
            {
                Text = text, TabStop = false, AutoSize = false,
                Margin = Padding.Empty, FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(185, 191, 204), ForeColor = Color.Black,
                Font = new Font("Tahoma", 8F, FontStyle.Bold), UseVisualStyleBackColor = false
            };
            button.FlatAppearance.BorderColor = Color.FromArgb(30, 30, 45);
            void Place()
            {
                var z = top.ClientSize.Width / 275f;
                button.SetBounds((int)Math.Round(x * z), (int)Math.Round(73 * z),
                    (int)Math.Ceiling(w * z), (int)Math.Ceiling(16 * z));
            }
            button.Click += (_, _) => click();
            top.Controls.Add(button);
            top.SizeChanged += (_, _) => Place();
            Shown += (_, _) => Place();
            Place();
        }

        Overlay("STEMS", 159, 46, () => ToggleWindow(stemsWindow!, false));
        Overlay("EQ", 207, 29, () => ToggleWindow(eqWindow!, true));
        Overlay("PL", 237, 31, () => playlistContainer.Visible = !playlistContainer.Visible);
        AddChordButton(top);

        var index = host.Controls.GetChildIndex(old);
        host.Controls.Add(root);
        host.Controls.SetChildIndex(root, index);
        host.Controls.Remove(old);

        MinimumSize = new Size(width + 30, height + 200);
        ClientSize = new Size(width + 20, LogicalToDeviceUnits(640));
        ResumeLayout(true);
    }

    private Form CreateSkinWindow(string title, Size size, bool resizable)
    {
        var window = new Form
        {
            Text = title,
            ClientSize = size,
            BackColor = SkinBack,
            ForeColor = SkinText,
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.Manual,
            FormBorderStyle = resizable ? FormBorderStyle.SizableToolWindow : FormBorderStyle.FixedToolWindow,
            Owner = this
        };
        window.FormClosing += (_, e) =>
        {
            if (e.CloseReason != CloseReason.UserClosing) return;
            e.Cancel = true;
            window.Hide();
        };
        return window;
    }

    private void ToggleWindow(Form window, bool upper)
    {
        if (window.Visible)
        {
            window.Hide();
            return;
        }

        var area = Screen.FromControl(this).WorkingArea;
        var x = Right + window.Width <= area.Right ? Right : area.Right - window.Width;
        var y = upper ? Top : Top + (eqWindow?.Height ?? 0);
        window.Location = new Point(
            Math.Max(area.Left, x),
            Math.Max(area.Top, Math.Min(y, area.Bottom - window.Height)));
        window.Show();
    }
}
