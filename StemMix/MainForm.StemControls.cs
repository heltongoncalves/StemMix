using StemMix.Models;
using StemMix.Controls;

namespace StemMix;

public partial class MainForm
{
    private void BuildStemControls()
    {
        ClearStemControls();
        if (stems is null)
        {
            return;
        }

        stemEmptyState.Visible = false;
        foreach (var stem in stems)
        {
            var channel = new MixerChannelControl
            {
                ChannelName = CultureName(stem.Name),
                AccentColor = AccentForStem(stem.Name),
                Volume = stem.Volume,
                IsMuted = stem.IsMuted,
                IsSolo = stem.IsSolo,
                PeakLevel = stem.PeakLevel,
                Tag = stem
            };
            channel.VolumeChanged += (_, _) =>
            {
                controller.SetStemVolume(stem, channel.Volume);
                MarkProjectDirty();
            };
            channel.MuteChanged += (_, _) =>
            {
                controller.SetStemMuted(stem, channel.IsMuted);
                MarkProjectDirty();
            };
            channel.SoloChanged += (_, _) =>
            {
                controller.SetStemSolo(stem, channel.IsSolo);
                MarkProjectDirty();
            };
            stemPanel.Controls.Add(channel);
        }

        masterChannel = new MixerChannelControl
        {
            ChannelName = "MASTER",
            AccentColor = Color.FromArgb(185, 148, 77),
            IsMaster = true,
            Volume = mixer?.MasterVolume ?? 1.0f
        };
        masterChannel.VolumeChanged += (_, _) =>
        {
            controller.SetMasterVolume(masterChannel.Volume);
            MarkProjectDirty();
        };
        stemPanel.Controls.Add(masterChannel);
    }

    private void ClearStemControls()
    {
        stemPanel.Controls.Clear();
        masterChannel = null;
        stemEmptyState.Visible = true;
    }

    private void SetProjectControlsEnabled(bool enabled)
    {
        saveProjectMenu.Enabled = enabled;
        exportMixMenu.Enabled = enabled;
        playButton.Enabled = enabled;
        pauseButton.Enabled = enabled;
        stopButton.Enabled = enabled;
        globalEqualizerControl.Enabled = enabled;
        waveformPreview.Enabled = enabled;
        UpdatePlaylistControlState();
    }

    private void SetSeparating(bool separating)
    {
        isSeparating = separating;
        createProjectMenu.Enabled = !separating;
        cancelSeparationMenu.Enabled = separating;
        saveProjectMenu.Enabled = !separating && stems is not null;
        playButton.Enabled = !separating && stems is not null;
        pauseButton.Enabled = !separating && stems is not null;
        stopButton.Enabled = !separating && stems is not null;
        exportMixMenu.Enabled = !separating && stems is not null;
        globalEqualizerControl.Enabled = !separating && stems is not null;
        waveformPreview.Enabled = !separating && stems is not null;
        playlistContainer.Enabled = !separating;
        foreach (Control control in stemPanel.Controls)
        {
            control.Enabled = !separating;
        }

        progressBar.Style = separating
            ? ProgressBarStyle.Marquee
            : ProgressBarStyle.Continuous;
        if (!separating)
        {
            UpdatePlaylistControlState();
        }
    }

    private void MarkProjectDirty()
    {
        if (stems is null)
        {
            return;
        }

        projectIsDirty = true;
        statusLabel.Text = "Alteracoes pendentes";
        autosaveTimer.Stop();
        autosaveTimer.Start();
    }

    private static string CultureName(string name) => name switch
    {
        "vocals" => "Voz",
        "drums" => "Bateria",
        "bass" => "Baixo",
        "guitar" => "Guitarra",
        "piano" => "Piano",
        "other" => "Outros",
        _ => name
    };

    private static Color AccentForStem(string name) => name switch
    {
        "vocals" => Color.FromArgb(80, 173, 235),
        "drums" => Color.FromArgb(231, 112, 95),
        "bass" => Color.FromArgb(192, 137, 232),
        "guitar" => Color.FromArgb(83, 198, 151),
        "piano" => Color.FromArgb(236, 183, 77),
        "other" => Color.FromArgb(147, 161, 181),
        _ => Color.FromArgb(54, 190, 160)
    };
}
