using System.Drawing;
using System.Windows.Forms;

namespace StemMix;

public partial class MainForm
{
    private void ApplyWinampCompact()
    {
        if (playlistContainer.Parent is not TableLayoutPanel root) return;
        var top = root.GetControlFromPosition(0, 1);
        var eq = root.GetControlFromPosition(0, 3);
        if (top is null || eq is null) return;

        var heights = new Dictionary<int, int>(); // altura fixa de cada linha

        void FitToWindow()
        {
            if (WindowState == FormWindowState.Minimized) return;

            // Acompanha a largura, mas player + EQ usam no maximo metade da altura,
            // sobrando espaco para playlist e mixers.
            var byWidth = root.ClientSize.Width - 8;
            var byHeight = ClientSize.Height / 2 * 275 / 211;
            var width = Math.Max(275, Math.Min(byWidth, byHeight));
            Fix(1, top, width, width * 96 / 275);
            Fix(3, eq, width, width * 115 / 275);
        }

        void Fix(int row, Control control, int width, int height)
        {
            heights[row] = height;
            control.Dock = DockStyle.None;
            control.Anchor = AnchorStyles.Top; // centralizado
            control.MinimumSize = Size.Empty;
            control.MaximumSize = Size.Empty;
            control.Size = new Size(width, height);
            control.MinimumSize = control.MaximumSize = new Size(width, height);
            control.Visible = true;
            root.RowStyles[row].SizeType = SizeType.Absolute;
            root.RowStyles[row].Height = height;
        }

        // Os ajustes antigos recalculam a linha pela largura da janela; reimpoe a altura real.
        root.Layout += (_, _) =>
        {
            foreach (var (row, height) in heights)
                if (root.RowStyles[row].Height > 0 && root.RowStyles[row].Height != height)
                    root.RowStyles[row].Height = height;
        };

        // Usa a altura util da tela para os mixers nao ficarem cortados.
        Shown += (_, _) =>
        {
            var area = Screen.FromControl(this).WorkingArea;
            Top = area.Top;
            Height = area.Height;
            FitToWindow();
        };

        root.SizeChanged += (_, _) => FitToWindow();
        FitToWindow();
    }
}
