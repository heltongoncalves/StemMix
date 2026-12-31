using StemMix.Controls;

namespace StemMix;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null!;
    private MenuStrip menuStrip = null!;
    private ToolStripMenuItem fileMenu = null!;
    private ToolStripMenuItem createProjectMenu = null!;
    private ToolStripMenuItem importYouTubeMenu = null!;
    private ToolStripMenuItem openMenu = null!;
    private ToolStripMenuItem openProjectMenu = null!;
    private ToolStripMenuItem recentProjectsMenu = null!;
    private ToolStripMenuItem saveProjectMenu = null!;
    private ToolStripMenuItem exportMixMenu = null!;
    private ToolStripMenuItem cancelSeparationMenu = null!;
    private ToolStripMenuItem settingsMenu = null!;
    private ToolStripMenuItem demucsPathMenu = null!;
    private Button previousButton = null!;
    private Button playButton = null!;
    private Button pauseButton = null!;
    private Button stopButton = null!;
    private Button nextButton = null!;
    private Label fileLabel = null!;
    private Label statusLabel = null!;
    private Label progressLabel = null!;
    private Label elapsedTimeLabel = null!;
    private Label durationLabel = null!;
    private ProgressBar progressBar = null!;
    private WaveformPreviewControl waveformPreview = null!;
    private GlobalEqualizerControl globalEqualizerControl = null!;
    private FlowLayoutPanel stemPanel = null!;
    private Panel stemListContainer = null!;
    private Label stemEmptyState = null!;
    private TableLayoutPanel rootLayout = null!;
    private TableLayoutPanel mixerLayout = null!;
    private Control playlistContainer = null!;
    private Panel playlistEntriesPanel = null!;
    private ListBox playlistListBox = null!;
    private Label playlistEmptyState = null!;
    private ComboBox savedPlaylistsComboBox = null!;
    private Button addProjectsButton = null!;
    private Button removePlaylistItemButton = null!;
    private Button renamePlaylistButton = null!;
    private Button savePlaylistAsButton = null!;
    private Button loadPlaylistButton = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        menuStrip = new MenuStrip();
        fileMenu = new ToolStripMenuItem("Arquivo");
        createProjectMenu = new ToolStripMenuItem("Importar MP3");
        importYouTubeMenu = new ToolStripMenuItem("Importar YouTube...");
        openMenu = new ToolStripMenuItem("Abrir");
        openProjectMenu = new ToolStripMenuItem("Abrir projeto...");
        recentProjectsMenu = new ToolStripMenuItem("Projetos recentes");
        saveProjectMenu = new ToolStripMenuItem("Salvar projeto");
        exportMixMenu = new ToolStripMenuItem("Exportar mix");
        cancelSeparationMenu = new ToolStripMenuItem("Cancelar separacao");
        settingsMenu = new ToolStripMenuItem("Configuracoes");
        demucsPathMenu = new ToolStripMenuItem("Definir caminho do Demucs...");
        previousButton = new Button();
        playButton = new Button();
        pauseButton = new Button();
        stopButton = new Button();
        nextButton = new Button();
        fileLabel = new Label();
        statusLabel = new Label();
        progressLabel = new Label();
        elapsedTimeLabel = CreateTimeLabel("00:00", ContentAlignment.MiddleLeft);
        durationLabel = CreateTimeLabel("00:00", ContentAlignment.MiddleRight);
        progressBar = new ProgressBar();
        waveformPreview = new WaveformPreviewControl();
        globalEqualizerControl = new GlobalEqualizerControl();
        stemPanel = new FlowLayoutPanel();
        stemListContainer = new Panel();
        stemEmptyState = new Label();

        SuspendLayout();

        BackColor = Color.FromArgb(34, 34, 34);
        ForeColor = Color.FromArgb(220, 220, 220);
        Font = new Font("Tahoma", 8.25F, FontStyle.Regular, GraphicsUnit.Point);

        menuStrip.BackColor = Color.FromArgb(22, 29, 41);
        menuStrip.ForeColor = ForeColor;
        menuStrip.Items.AddRange(new ToolStripItem[] { fileMenu, settingsMenu });
        openMenu.DropDownItems.AddRange(new ToolStripItem[]
        {
            openProjectMenu,
            recentProjectsMenu
        });
        fileMenu.DropDownItems.AddRange(new ToolStripItem[]
        {
            createProjectMenu,
            importYouTubeMenu,
            new ToolStripSeparator(),
            openMenu,
            new ToolStripSeparator(),
            saveProjectMenu,
            exportMixMenu,
            cancelSeparationMenu,
            new ToolStripSeparator(),
            new ToolStripMenuItem("Sair", null, (_, _) => Close())
        });
        settingsMenu.DropDownItems.Add(demucsPathMenu);
        fileMenu.ForeColor = ForeColor;
        settingsMenu.ForeColor = ForeColor;
        openProjectMenu.Click += OpenProjectMenu_Click;
        saveProjectMenu.Click += SaveProjectMenu_Click;
        demucsPathMenu.Click += DemucsPathMenu_Click;

        ConfigureTransportButton(previousButton, "⏮", "Faixa anterior", Color.FromArgb(38, 49, 67));
        ConfigureTransportButton(playButton, "▶", "Reproduzir", Color.FromArgb(41, 136, 91));
        ConfigureTransportButton(pauseButton, "Ⅱ", "Pausar", Color.FromArgb(38, 49, 67));
        ConfigureTransportButton(stopButton, "■", "Parar", Color.FromArgb(38, 49, 67));
        ConfigureTransportButton(nextButton, "⏭", "Proxima faixa", Color.FromArgb(38, 49, 67));
        cancelSeparationMenu.Enabled = false;
        saveProjectMenu.Enabled = false;
        exportMixMenu.Enabled = false;
        playButton.Enabled = false;
        pauseButton.Enabled = false;
        stopButton.Enabled = false;
        createProjectMenu.Click += CreateProjectMenu_Click;
        importYouTubeMenu.Click += ImportYouTubeMenu_Click;
        cancelSeparationMenu.Click += CancelButton_Click;
        exportMixMenu.Click += ExportButton_Click;
        playButton.Click += PlayButton_Click;
        pauseButton.Click += PauseButton_Click;
        stopButton.Click += StopButton_Click;
        previousButton.Click += PreviousButton_Click;
        nextButton.Click += NextButton_Click;

        fileLabel.Text = "Nenhum projeto carregado";
        fileLabel.AutoEllipsis = true;
        fileLabel.Dock = DockStyle.Fill;
        fileLabel.TextAlign = ContentAlignment.MiddleLeft;
        fileLabel.Font = new Font(Font.FontFamily, 10F, FontStyle.Bold);
        statusLabel.Text = "Pronto";
        statusLabel.Dock = DockStyle.Fill;
        statusLabel.TextAlign = ContentAlignment.MiddleRight;
        statusLabel.ForeColor = Color.FromArgb(150, 164, 184);
        progressLabel.Text = "";
        progressLabel.Dock = DockStyle.Fill;
        progressLabel.TextAlign = ContentAlignment.MiddleLeft;
        progressLabel.ForeColor = Color.FromArgb(150, 164, 184);

        rootLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = BackColor,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(14, 6, 14, 8)
        };
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));

        var header = new Panel { Dock = DockStyle.Fill, BackColor = BackColor };
        var brandMark = new Label
        {
            Text = "S",
            Dock = DockStyle.Left,
            Width = 48,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font(Font.FontFamily, 21F, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.FromArgb(111, 91, 214)
        };
        var brandText = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14, 5, 0, 0) };
        brandText.Controls.Add(new Label
        {
            Text = "StemMix",
            Dock = DockStyle.Top,
            Height = 34,
            Font = new Font(Font.FontFamily, 19F, FontStyle.Bold),
            ForeColor = Color.FromArgb(243, 246, 252)
        });
        brandText.Controls.Add(new Label
        {
            Text = "SEPARACAO E MIXAGEM LOCAL",
            Dock = DockStyle.Bottom,
            Height = 22,
            Font = new Font(Font.FontFamily, 8F, FontStyle.Bold),
            ForeColor = Color.FromArgb(139, 154, 177)
        });
        header.Controls.Add(brandText);
        header.Controls.Add(brandMark);

        var metadata = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            BackColor = BackColor,
            Padding = new Padding(2, 4, 2, 0)
        };
        metadata.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72));
        metadata.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        metadata.Controls.Add(fileLabel, 0, 0);
        metadata.Controls.Add(statusLabel, 1, 0);

        stemListContainer.Dock = DockStyle.Fill;
        stemListContainer.AutoScroll = true;
        stemListContainer.BackColor = Color.FromArgb(22, 29, 41);
        stemListContainer.Padding = new Padding(6, 4, 6, 6);

        stemEmptyState.Text = "Importe um audio e separe as faixas para abrir o mixer.";
        stemEmptyState.Dock = DockStyle.Fill;
        stemEmptyState.TextAlign = ContentAlignment.MiddleCenter;
        stemEmptyState.ForeColor = Color.FromArgb(139, 154, 177);
        stemEmptyState.Font = new Font("Segoe UI", 10F);
        stemListContainer.Controls.Add(stemEmptyState);

        stemPanel.Dock = DockStyle.Top;
        stemPanel.AutoSize = true;
        stemPanel.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        stemPanel.BackColor = Color.FromArgb(22, 29, 41);
        stemPanel.FlowDirection = FlowDirection.LeftToRight;
        stemPanel.WrapContents = false;
        stemPanel.Margin = new Padding(0);
        stemPanel.Padding = new Padding(0);
        stemPanel.AutoScroll = false;
        stemListContainer.Controls.Add(stemPanel);

        var player = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.FromArgb(22, 29, 41),
            Padding = new Padding(12, 8, 12, 8)
        };
        player.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        player.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        player.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        var playbackControls = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            BackColor = Color.FromArgb(22, 29, 41),
            Padding = new Padding(0),
            Margin = new Padding(0)
        };
        playbackControls.Controls.Add(previousButton);
        playbackControls.Controls.Add(playButton);
        playbackControls.Controls.Add(pauseButton);
        playbackControls.Controls.Add(stopButton);
        playbackControls.Controls.Add(nextButton);
        playbackControls.Controls.Add(new Label
        {
            Text = "PLAYER",
            Width = 75,
            Height = 42,
            TextAlign = ContentAlignment.MiddleRight,
            ForeColor = Color.FromArgb(135, 153, 177),
            Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            Margin = new Padding(12, 0, 0, 0)
        });
        player.Controls.Add(playbackControls, 0, 0);

        waveformPreview.Dock = DockStyle.Fill;
        waveformPreview.Margin = new Padding(0, 2, 0, 2);
        waveformPreview.SeekRequested += WaveformPreview_SeekRequested;
        player.Controls.Add(waveformPreview, 0, 1);

        var timeRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            BackColor = Color.FromArgb(22, 29, 41),
            Padding = new Padding(0)
        };
        timeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        timeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        timeRow.Controls.Add(elapsedTimeLabel, 0, 0);
        timeRow.Controls.Add(durationLabel, 1, 0);
        player.Controls.Add(timeRow, 0, 2);

        playlistContainer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.FromArgb(22, 29, 41),
            Padding = new Padding(8, 5, 8, 7)
        };
        var playlistLayout = (TableLayoutPanel)playlistContainer;
        playlistLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        playlistLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var playlistActions = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            BackColor = Color.FromArgb(22, 29, 41),
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        savedPlaylistsComboBox = new ComboBox
        {
            Width = 150,
            DropDownStyle = ComboBoxStyle.DropDownList,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(11, 16, 23),
            ForeColor = Color.FromArgb(224, 232, 243),
            Font = new Font("Segoe UI", 9F),
            Margin = new Padding(0, 3, 6, 0)
        };
        addProjectsButton = CreatePlaylistButton("Adicionar projetos");
        addProjectsButton.Width = 120;
        addProjectsButton.AutoSize = false;
        removePlaylistItemButton = CreatePlaylistButton("Remover");
        removePlaylistItemButton.Width = 75;
        removePlaylistItemButton.AutoSize = false;
        renamePlaylistButton = CreatePlaylistButton("Renomear");
        renamePlaylistButton.Width = 85;
        renamePlaylistButton.AutoSize = false;
        savePlaylistAsButton = CreatePlaylistButton("Salvar como");
        savePlaylistAsButton.Width = 90;
        savePlaylistAsButton.AutoSize = false;
        loadPlaylistButton = CreatePlaylistButton("Abrir");
        loadPlaylistButton.Width = 60;
        loadPlaylistButton.AutoSize = false;
        removePlaylistItemButton.Click += RemovePlaylistItem_Click;
        renamePlaylistButton.Click += RenamePlaylist_Click;
        addProjectsButton.Click += AddProjectsToPlaylist_Click;
        savePlaylistAsButton.Click += SavePlaylistAs_Click;
        loadPlaylistButton.Click += LoadPlaylist_Click;
        playlistActions.Controls.Add(savedPlaylistsComboBox);
        playlistActions.Controls.Add(loadPlaylistButton);
        playlistActions.Controls.Add(savePlaylistAsButton);
        playlistActions.Controls.Add(addProjectsButton);
        playlistActions.Controls.Add(removePlaylistItemButton);
        playlistActions.Controls.Add(renamePlaylistButton);
        playlistLayout.Controls.Add(playlistActions, 0, 0);

        playlistListBox = new ListBox
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(11, 16, 23),
            ForeColor = Color.FromArgb(34, 213, 112),
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Consolas", 10F),
            IntegralHeight = false,
            SelectionMode = SelectionMode.One,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 30,
            AllowDrop = true,
            Margin = new Padding(0)
        };
        playlistListBox.SelectedIndexChanged += PlaylistListBox_SelectedIndexChanged;
        playlistListBox.DrawItem += PlaylistListBox_DrawItem;
        playlistListBox.DoubleClick += PlaylistListBox_DoubleClick;
        playlistListBox.MouseDown += PlaylistListBox_MouseDown;
        playlistListBox.MouseMove += PlaylistListBox_MouseMove;
        playlistListBox.DragEnter += PlaylistListBox_DragOver;
        playlistListBox.DragOver += PlaylistListBox_DragOver;
        playlistListBox.DragDrop += PlaylistListBox_DragDrop;
        playlistEntriesPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(11, 16, 23),
            Margin = new Padding(0)
        };
        playlistEntriesPanel.Controls.Add(playlistListBox);
        playlistEmptyState = new Label
        {
            Text = "A playlist esta vazia. Adicione projetos para comecar a reproduzir.",
            Dock = DockStyle.Fill,
            ForeColor = Color.FromArgb(113, 130, 151),
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 10F)
        };
        playlistEntriesPanel.Controls.Add(playlistEmptyState);
        playlistLayout.Controls.Add(playlistEntriesPanel, 0, 1);

        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = BackColor,
            Padding = new Padding(0, 3, 0, 0)
        };
        footer.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        footer.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        footer.Controls.Add(progressLabel, 0, 0);
        progressBar.Dock = DockStyle.Fill;
        progressBar.Style = ProgressBarStyle.Continuous;
        progressBar.BackColor = Color.FromArgb(22, 29, 41);
        footer.Controls.Add(progressBar, 0, 1);

        var workspaceTabs = new TabControl
        {
            Dock = DockStyle.Fill,
            Appearance = TabAppearance.Normal,
            Padding = new Point(12, 4)
        };
        var playerPage = new TabPage("PLAYER")
        {
            BackColor = Color.FromArgb(22, 29, 41),
            Padding = new Padding(8)
        };
        var mixerPage = new TabPage("MIXER")
        {
            BackColor = Color.FromArgb(22, 29, 41),
            Padding = new Padding(8)
        };
        var playerPageLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.FromArgb(22, 29, 41),
            Padding = new Padding(0)
        };
        playerPageLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        playerPageLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));
        playerPageLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        playerPageLayout.Controls.Add(metadata, 0, 0);
        playerPageLayout.Controls.Add(player, 0, 1);
        playerPageLayout.Controls.Add(playlistContainer, 0, 2);
        playerPage.Controls.Add(playerPageLayout);

        mixerLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.FromArgb(22, 29, 41),
            Padding = new Padding(0)
        };
        mixerLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 31));
        mixerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        globalEqualizerControl.Dock = DockStyle.Fill;
        stemListContainer.Dock = DockStyle.Fill;
        mixerLayout.Controls.Add(globalEqualizerControl, 0, 0);
        mixerLayout.Controls.Add(stemListContainer, 0, 1);
        mixerPage.Controls.Add(mixerLayout);
        workspaceTabs.TabPages.Add(playerPage);
        workspaceTabs.TabPages.Add(mixerPage);

        rootLayout.Controls.Add(header, 0, 0);
        rootLayout.Controls.Add(workspaceTabs, 0, 1);
        rootLayout.Controls.Add(footer, 0, 2);

        menuStrip.Dock = DockStyle.Top;
        Controls.Add(rootLayout);
        Controls.Add(menuStrip);
        MainMenuStrip = menuStrip;

        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1100, 700);
        MinimumSize = new Size(800, 600);
        Text = "StemMix — Classic";
        Name = "MainForm";
        Text = "StemMix";
        StartPosition = FormStartPosition.CenterScreen;
        FormClosing += MainForm_FormClosing;
        ResumeLayout(false);
    }

    private void ConfigureTransportButton(Button button, string symbol, string tooltip, Color color)
    {
        button.Text = symbol;
        button.Size = new Size(48, 42);
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = Color.FromArgb(54, 68, 87);
        button.BackColor = color;
        button.ForeColor = Color.White;
        button.Font = new Font("Segoe UI Symbol", 14F, FontStyle.Bold);
        button.AccessibleName = tooltip;
        button.Cursor = Cursors.Hand;
        button.UseVisualStyleBackColor = false;
        button.Margin = new Padding(0, 0, 5, 0);
        new ToolTip(components).SetToolTip(button, tooltip);
    }

    private static Button CreatePlaylistButton(string text) => new()
    {
        Text = text,
        AutoSize = false,
        Height = 29,
        FlatStyle = FlatStyle.Flat,
        FlatAppearance = { BorderSize = 0 },
        BackColor = Color.FromArgb(38, 49, 67),
        ForeColor = Color.FromArgb(224, 232, 243),
        Font = new Font("Segoe UI", 8F, FontStyle.Bold),
        Cursor = Cursors.Hand,
        UseVisualStyleBackColor = false,
        Margin = new Padding(0, 2, 6, 0),
        Padding = new Padding(5, 0, 5, 0)
    };

    private static Label CreateTimeLabel(string text, ContentAlignment alignment) => new()
    {
        Text = text,
        Dock = DockStyle.Fill,
        TextAlign = alignment,
        ForeColor = Color.FromArgb(139, 154, 177),
        Font = new Font("Segoe UI", 8F)
    };
}
