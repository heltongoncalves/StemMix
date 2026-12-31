using StemMix.Controls;
using StemMix.Models;

namespace StemMix;

public partial class MainForm
{
    private async void PlayButton_Click(object? sender, EventArgs e)
    {
        if (playlistListBox.SelectedItem is ProjectPlaylistItem selected &&
            (mixer is null || !IsPlaylistProjectLoaded(selected)))
        {
            await PlaySelectedPlaylistItemAsync();
            return;
        }

        if (mixer is null)
        {
            return;
        }

        if (mixer.PlaybackState == NAudio.Wave.PlaybackState.Playing)
        {
            mixer.Pause();
            wasPlaybackActive = false;
        }
        else
        {
            mixer.Play();
            wasPlaybackActive = true;
        }

        UpdatePlaybackPosition();
        UpdatePlaybackButtons();
    }

    private void PauseButton_Click(object? sender, EventArgs e)
    {
        mixer?.Pause();
        wasPlaybackActive = false;
        UpdatePlaybackPosition();
        UpdatePlaybackButtons();
    }

    private void StopButton_Click(object? sender, EventArgs e)
    {
        mixer?.Stop();
        wasPlaybackActive = false;
        UpdatePlaybackPosition();
        UpdatePlaybackButtons();
    }

    private void PreviousButton_Click(object? sender, EventArgs e)
    {
        if (mixer is not null && playlistListBox.Items.Count == 0)
        {
            mixer.Seek(TimeSpan.Zero);
            UpdatePlaybackPosition();
            return;
        }

        if (mixer is not null &&
            (playlistListBox.SelectedItem is not ProjectPlaylistItem selected ||
             IsPlaylistProjectLoaded(selected)) &&
            mixer.CurrentTime > TimeSpan.FromSeconds(3))
        {
            mixer.Seek(TimeSpan.Zero);
            UpdatePlaybackPosition();
            return;
        }

        _ = PlayAdjacentPlaylistItemAsync(-1);
    }

    private void NextButton_Click(object? sender, EventArgs e) =>
        _ = PlayAdjacentPlaylistItemAsync(1);

    private void WaveformPreview_SeekRequested(object? sender, WaveformSeekEventArgs e)
    {
        if (mixer is null)
        {
            return;
        }

        mixer.Seek(e.Position);
        UpdatePlaybackPosition();
    }

    private void GlobalEqualizerControl_GainChanged(object? sender, EventArgs e)
    {
        controller.SetEqualizer(
            globalEqualizerControl.PreampGainDb,
            globalEqualizerControl.GainsDb,
            globalEqualizerControl.IsEnabled);
        if (mixer is null)
        {
            return;
        }
        progressLabel.Text = mixer.EqualizerEnabled ? "Equalizador ativo" : "Equalizador ignorado";
        MarkProjectDirty();
    }

    private void GlobalEqualizerControl_MinimizedChanged(object? sender, EventArgs e)
    {
        mixerLayout.RowStyles[0].Height = globalEqualizerControl.IsMinimized ? 31 : 215;
    }

    private async void PlaybackTimer_Tick(object? sender, EventArgs e)
    {
        var playbackActive = mixer?.PlaybackState == NAudio.Wave.PlaybackState.Playing;
        var playbackEnded = !playbackActive && wasPlaybackActive &&
                            mixer is not null &&
                            mixer.Duration > TimeSpan.Zero &&
                            mixer.CurrentTime >= mixer.Duration - TimeSpan.FromMilliseconds(300);
        wasPlaybackActive = playbackActive;

        UpdatePlaybackPosition();
        foreach (MixerChannelControl channel in stemPanel.Controls.OfType<MixerChannelControl>())
        {
            channel.PeakLevel = !playbackActive
                ? 0.0f
                : channel.IsMaster
                    ? mixer?.MasterPeakLevel ?? 0.0f
                    : (channel.Tag as StemMix.Models.StemTrack)?.PeakLevel ?? 0.0f;
        }

        UpdatePlaybackButtons();
        if (playbackEnded)
        {
            await PlayAdjacentPlaylistItemAsync(1, requireConfirmation: false);
        }
    }

    private void UpdatePlaybackButtons()
    {
        var isPlaying = mixer?.PlaybackState == NAudio.Wave.PlaybackState.Playing;
        playButton.BackColor = isPlaying
            ? WinampTheme.Transport
            : WinampTheme.TransportActive;
        pauseButton.BackColor = isPlaying
            ? Color.FromArgb(111, 91, 214)
            : WinampTheme.Transport;
        UpdatePlaylistControlState();
    }

    private void UpdatePlaybackPosition()
    {
        if (mixer is null)
        {
            elapsedTimeLabel.Text = "00:00";
            durationLabel.Text = "00:00";
            waveformPreview.Position = TimeSpan.Zero;
            return;
        }

        var duration = mixer.Duration;
        var position = mixer.CurrentTime;
        waveformPreview.Position = position;
        elapsedTimeLabel.Text = FormatTime(position);
        durationLabel.Text = FormatTime(duration);
    }

    private static string FormatTime(TimeSpan time) =>
        time.TotalHours >= 1 ? time.ToString(@"h\:mm\:ss") : time.ToString(@"m\:ss");
}
