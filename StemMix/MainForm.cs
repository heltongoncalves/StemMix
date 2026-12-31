using StemMix.Models;
using StemMix.Services;
using StemMix.Controls;
using StemMix.Controllers;

namespace StemMix;

public partial class MainForm : Form
{
    private readonly StemMixController controller = new();
    private readonly System.Windows.Forms.Timer autosaveTimer;
    private readonly System.Windows.Forms.Timer playbackTimer;
    private IReadOnlyList<StemTrack>? stems
    {
        get => controller.Stems;
        set => controller.SetStems(value);
    }
    private StemMixerService? mixer
    {
        get => controller.Mixer;
        set => controller.SetMixer(value);
    }
    private ProjectService projectService => controller.Projects;
    private PlaylistService playlistService => controller.Playlists;
    private StemCacheService cache => controller.Cache;
    private AppSettingsService appSettings => controller.AppSettings;
    private MixerChannelControl? masterChannel;
    private CancellationTokenSource? separationCancellation;
    private CancellationTokenSource? waveformLoadCancellation;
    private string? inputPath
    {
        get => controller.InputPath;
        set => controller.SetInputPath(value);
    }
    private string? currentProjectDirectory
    {
        get => controller.CurrentProjectDirectory;
        set => controller.SetCurrentProjectDirectory(value);
    }
    private bool projectIsDirty
    {
        get => controller.ProjectIsDirty;
        set
        {
            if (value)
            {
                controller.MarkProjectDirty();
            }
            else
            {
                controller.SetProjectDirty(false);
            }
        }
    }
    private bool wasPlaybackActive
    {
        get => controller.WasPlaybackActive;
        set => controller.WasPlaybackActive = value;
    }
    private bool isSeparating
    {
        get => controller.IsSeparating;
        set => controller.IsSeparating = value;
    }
    private string demucsExecutablePath = "";
    private bool playlistIsDirty;
    private bool updatingPlaylistUi;
    private int playlistDragIndex = -1;
    private Point playlistDragStart;
    private string? currentPlaylistName;

    public MainForm()
    {
        InitializeComponent();
        WinampTheme.Apply(this);
        BackColor = WinampTheme.Background;
        ForeColor = WinampTheme.Text;
        SetProjectControlsEnabled(false);
        globalEqualizerControl.GainChanged += GlobalEqualizerControl_GainChanged;
        globalEqualizerControl.MinimizedChanged += GlobalEqualizerControl_MinimizedChanged;
        globalEqualizerControl.IsMinimized = true;
        autosaveTimer = new System.Windows.Forms.Timer(components) { Interval = 750 };
        autosaveTimer.Tick += AutosaveTimer_Tick;
        playbackTimer = new System.Windows.Forms.Timer(components) { Interval = 250 };
        playbackTimer.Tick += PlaybackTimer_Tick;
        playbackTimer.Start();
        try
        {
            demucsExecutablePath = appSettings.GetDemucsExecutablePath();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            ShowError("Nao foi possivel ler as configuracoes. Escolha o executavel Demucs no menu Configuracoes.", ex);
        }
        RefreshRecentProjects();
        RefreshSavedPlaylists();
        RestoreLastOpenedPlaylist();
        UpdatePlaylistControlState();
        ApplyWinampSkin();
        Load += (_, _) => DetachWinampWindows();
        ApplyWinampTitleBar();
        WinampChildWindows.Attach(this);
        // Escala automatica desativada: o player usa tamanho fixo.
        ApplyWinampTop();
        ApplyWinampCompact();
    }

    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        autosaveTimer.Stop();
        if (projectIsDirty && !SaveProjectState(showSuccess: false))
        {
            e.Cancel = true;
            return;
        }

        if (playlistIsDirty && !ConfirmPlaylistChanges())
        {
            e.Cancel = true;
            return;
        }

        controller.Dispose();
        separationCancellation?.Cancel();
        waveformLoadCancellation?.Cancel();
        playbackTimer.Stop();
    }

    private static void ShowError(string context, Exception exception)
    {
        MessageBox.Show($"{context}\n\n{exception.Message}", "StemMix",
            MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
