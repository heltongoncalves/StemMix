using System.Text.Json;
using StemMix.Models;

namespace StemMix.Services;

public sealed class PlaylistService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string playlistDirectory;
    private readonly string lastOpenedPlaylistFile;

    public PlaylistService(string workspacePath)
    {
        playlistDirectory = Path.Combine(workspacePath, "Playlists");
        lastOpenedPlaylistFile = Path.Combine(playlistDirectory, "last-opened.txt");
    }

    public IReadOnlyList<string> GetPlaylistNames()
    {
        if (!Directory.Exists(playlistDirectory))
        {
            return Array.Empty<string>();
        }

        return Directory.GetFiles(playlistDirectory, "*.playlist.json")
            .Select(path => Path.GetFileName(path)[..^".playlist.json".Length])
            .OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public ProjectPlaylist Load(string name)
    {
        var path = GetPlaylistPath(name);
        using var stream = File.OpenRead(path);
        var playlist = JsonSerializer.Deserialize<ProjectPlaylist>(stream)
            ?? throw new InvalidDataException($"A playlist '{name}' esta vazia ou invalida.");

        if (string.IsNullOrWhiteSpace(playlist.Name) || playlist.Items is null ||
            playlist.Items.Any(item => item is null ||
                                       string.IsNullOrWhiteSpace(item.ProjectFile) ||
                                       string.IsNullOrWhiteSpace(item.ProjectName)))
        {
            throw new InvalidDataException($"A playlist '{name}' esta invalida.");
        }

        return playlist;
    }

    public string? GetLastOpenedPlaylistName()
    {
        if (!File.Exists(lastOpenedPlaylistFile))
        {
            return null;
        }

        var name = File.ReadAllText(lastOpenedPlaylistFile).Trim();
        return string.IsNullOrWhiteSpace(name) ? null : name;
    }

    public void SaveLastOpenedPlaylistName(string name)
    {
        _ = GetPlaylistPath(name);
        Directory.CreateDirectory(playlistDirectory);
        var temporaryPath = lastOpenedPlaylistFile + ".tmp";
        File.WriteAllText(temporaryPath, name.Trim());
        File.Move(temporaryPath, lastOpenedPlaylistFile, true);
    }

    public void Save(string name, IReadOnlyList<ProjectPlaylistItem> items)
    {
        if (items.Any(item => string.IsNullOrWhiteSpace(item.ProjectFile) ||
                              string.IsNullOrWhiteSpace(item.ProjectName) ||
                              !File.Exists(item.ProjectFile)))
        {
            throw new FileNotFoundException("A playlist contem um projeto ausente ou invalido.");
        }

        Directory.CreateDirectory(playlistDirectory);
        var playlist = new ProjectPlaylist
        {
            Name = name,
            Items = items.Select(item => new ProjectPlaylistItem
            {
                ProjectFile = Path.GetFullPath(item.ProjectFile),
                ProjectName = item.ProjectName,
                Duration = item.Duration
            }).ToList()
        };
        var path = GetPlaylistPath(name);
        var temporaryPath = path + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(playlist, JsonOptions));
        File.Move(temporaryPath, path, true);
    }

    private string GetPlaylistPath(string name)
    {
        var normalizedName = name.Trim();
        if (string.IsNullOrWhiteSpace(normalizedName) ||
            normalizedName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            normalizedName.Contains('/') || normalizedName.Contains('\\'))
        {
            throw new ArgumentException("Informe um nome de playlist valido.", nameof(name));
        }

        return Path.Combine(playlistDirectory, $"{normalizedName}.playlist.json");
    }
}
