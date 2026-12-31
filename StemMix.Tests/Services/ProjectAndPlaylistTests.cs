using StemMix.Models;
using StemMix.Services;
using Xunit;

namespace StemMix.Tests.Services;

public sealed class ProjectAndPlaylistTests
{
    [Fact]
    public void ProjectService_SaveAndRead_RoundTripsProject()
    {
        var root = CreateTempDirectory();
        try
        {
            var projectDirectory = Path.Combine(root, "Workspace", "Song");
            var source = Path.Combine(root, "Song.wav");
            Directory.CreateDirectory(projectDirectory);
            File.WriteAllBytes(source, new byte[] { 1, 2, 3 });

            var stems = Enumerable.Range(0, 6).Select(index =>
            {
                var path = Path.Combine(projectDirectory, $"{index}.wav");
                File.WriteAllBytes(path, new byte[] { 1 });
                return new StemTrack($"stem-{index}", path)
                {
                    Volume = 0.75f,
                    IsMuted = index == 1,
                    IsSolo = index == 2
                };
            }).ToList();

            var service = new ProjectService(Path.Combine(root, "Workspace"));
            service.SaveProject(projectDirectory, source, stems, 0.8f, 1.5f,
                Enumerable.Repeat(0f, 10).ToList(), true);

            var saved = service.ReadProject(Path.Combine(projectDirectory, "project.json"));

            Assert.Equal("Song", saved.ProjectName);
            Assert.Equal(0.8f, saved.MasterVolume);
            Assert.Equal(1.5f, saved.PreampGainDb);
            Assert.True(saved.EqualizerEnabled);
            Assert.Equal(6, saved.Stems.Count);
            Assert.Equal(0.75f, saved.Stems[0].Volume);
            Assert.True(saved.Stems[1].IsMuted);
            Assert.True(saved.Stems[2].IsSolo);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public void PlaylistService_SaveAndLoad_RoundTripsItems()
    {
        var root = CreateTempDirectory();
        try
        {
            var workspace = Path.Combine(root, "Workspace");
            var projectFile = Path.Combine(root, "project.json");
            File.WriteAllText(projectFile, "{}");

            var service = new PlaylistService(workspace);
            var items = new[]
            {
                new ProjectPlaylistItem
                {
                    ProjectFile = projectFile,
                    ProjectName = "Song",
                    Duration = TimeSpan.FromMinutes(3)
                }
            };

            service.Save("Studio", items);
            var loaded = service.Load("Studio");

            Assert.Equal("Studio", loaded.Name);
            Assert.Single(loaded.Items);
            Assert.Equal("Song", loaded.Items[0].ProjectName);
            Assert.Equal(TimeSpan.FromMinutes(3), loaded.Items[0].Duration);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Fact]
    public void PlaylistService_Save_RejectsInvalidName()
    {
        var root = CreateTempDirectory();
        try
        {
            var service = new PlaylistService(root);
            Assert.Throws<ArgumentException>(() =>
                service.Save("../bad", Array.Empty<ProjectPlaylistItem>()));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "StemMixTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
