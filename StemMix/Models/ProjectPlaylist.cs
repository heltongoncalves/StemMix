namespace StemMix.Models;

public sealed class ProjectPlaylist
{
    public string Name { get; set; } = "";
    public List<ProjectPlaylistItem> Items { get; set; } = new();
}

public sealed class ProjectPlaylistItem
{
    public string ProjectFile { get; set; } = "";
    public string ProjectName { get; set; } = "";
    public TimeSpan? Duration { get; set; }

    public override string ToString() => ProjectName;
}
