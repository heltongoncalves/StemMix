using StemMix.Controllers;
using StemMix.Models;
using Xunit;

namespace StemMix.Tests.Controllers;

public sealed class StemMixControllerTests
{
    [Fact]
    public void ImportAudio_ResetProjectSessionState()
    {
        var controller = new StemMixController();

        controller.SetStems(new[] { new StemTrack("vocals", "vocals.wav") });
        controller.SetCurrentProjectDirectory("C:\\old");
        controller.MarkProjectDirty();

        controller.ImportAudio("C:\\music\\song.wav");

        Assert.Null(controller.Stems);
        Assert.Null(controller.Mixer);
        Assert.Null(controller.CurrentProjectDirectory);
        Assert.Equal("C:\\music\\song.wav", controller.InputPath);
        Assert.False(controller.ProjectIsDirty);
    }

    [Fact]
    public void SetStemVolume_MarksProjectDirtyAndKeepsVolume()
    {
        var controller = new StemMixController();
        var stem = new StemTrack("drums", "drums.wav");
        controller.SetStems(new[] { stem });

        controller.SetStemVolume(stem, 0.42f);

        Assert.Equal(0.42f, stem.Volume);
        Assert.True(controller.ProjectIsDirty);
    }

    [Fact]
    public void SetMutedAndSolo_UpdateStemState()
    {
        var controller = new StemMixController();
        var stem = new StemTrack("bass", "bass.wav");
        controller.SetStems(new[] { stem });

        controller.SetStemMuted(stem, true);
        controller.SetStemSolo(stem, true);

        Assert.True(stem.IsMuted);
        Assert.True(stem.IsSolo);
    }
}
