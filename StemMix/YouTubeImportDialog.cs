using System;
using System.Drawing;
using System.Windows.Forms;

namespace StemMix;

public sealed class YouTubeImportDialog : Form
{
    private readonly TextBox urlTextBox = new();
    private readonly ComboBox qualityCombo = new();
    private readonly Button okButton = new();
    private readonly Button cancelButton = new();

    public YouTubeImportDialog()
    {
        Text = "Importar do YouTube";
        Size = new Size(520, 220);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        AcceptButton = okButton;
        CancelButton = cancelButton;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 4,
            Padding = new Padding(16),
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var urlLabel = new Label { Text = "URL do vídeo do YouTube:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        urlTextBox.Dock = DockStyle.Fill;
        urlTextBox.Anchor = AnchorStyles.Left | AnchorStyles.Right;

        var qualityLabel = new Label { Text = "Qualidade do áudio:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        qualityCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        qualityCombo.Items.AddRange(new object[]
        {
            "Melhor disponível",
            "320 kbps",
            "256 kbps",
            "192 kbps",
            "128 kbps"
        });
        qualityCombo.SelectedIndex = 0;
        qualityCombo.Dock = DockStyle.Fill;
        qualityCombo.Anchor = AnchorStyles.Left | AnchorStyles.Right;

        okButton.Text = "Importar";
        okButton.DialogResult = DialogResult.OK;
        okButton.Dock = DockStyle.Fill;
        okButton.Anchor = AnchorStyles.Left | AnchorStyles.Right;

        cancelButton.Text = "Cancelar";
        cancelButton.DialogResult = DialogResult.Cancel;
        cancelButton.Dock = DockStyle.Fill;
        cancelButton.Anchor = AnchorStyles.Left | AnchorStyles.Right;

        layout.Controls.Add(urlLabel, 0, 0);
        layout.SetColumnSpan(urlLabel, 2);
        layout.Controls.Add(urlTextBox, 0, 1);
        layout.SetColumnSpan(urlTextBox, 2);
        layout.Controls.Add(qualityLabel, 0, 2);
        layout.SetColumnSpan(qualityLabel, 2);
        layout.Controls.Add(qualityCombo, 0, 3);
        layout.SetColumnSpan(qualityCombo, 2);

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(16, 8, 16, 16),
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };
        buttonPanel.Controls.Add(cancelButton);
        buttonPanel.Controls.Add(okButton);

        Controls.Add(layout);
        Controls.Add(buttonPanel);
    }

    public string Url => urlTextBox.Text.Trim();
    public string Quality => qualityCombo.SelectedItem?.ToString() ?? "Melhor disponível";
}
