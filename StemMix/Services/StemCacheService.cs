using System.Security.Cryptography;
using StemMix.Models;

namespace StemMix.Services;

public sealed class StemCacheService
{
    private readonly string cacheRoot;

    public StemCacheService(string? cacheRoot = null)
    {
        this.cacheRoot = cacheRoot ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "StemMix",
            "cache");
    }

    public async Task<IReadOnlyList<StemTrack>?> TryGetAsync(string inputPath)
    {
        var stemDirectory = GetStemDirectory(inputPath);
        if (!Directory.Exists(stemDirectory))
        {
            return null;
        }

        var names = new[] { "vocals", "drums", "bass", "guitar", "piano", "other" };
        var stems = new List<StemTrack>();
        foreach (var name in names)
        {
            var path = Path.Combine(stemDirectory, $"{name}.wav");
            if (!File.Exists(path))
            {
                return null;
            }

            stems.Add(new StemTrack(name, path));
        }

        await Task.CompletedTask;
        return stems;
    }

    public string GetOutputDirectory(string inputPath)
    {
        var hash = ComputeHash(inputPath);
        var directory = Path.Combine(cacheRoot, hash);
        Directory.CreateDirectory(directory);
        return directory;
    }

    private string GetStemDirectory(string inputPath)
    {
        var root = GetOutputDirectory(inputPath);
        var inputName = Path.GetFileNameWithoutExtension(inputPath);
        var direct = Path.Combine(root, "htdemucs_6s", inputName);
        return Directory.Exists(direct)
            ? direct
            : Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories)
                .FirstOrDefault(directory =>
                    names.All(name => File.Exists(Path.Combine(directory, $"{name}.wav"))))
                ?? Path.Combine(root, "__missing__");
    }

    private static string ComputeHash(string inputPath)
    {
        using var stream = File.OpenRead(inputPath);
        var bytes = SHA256.HashData(stream);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static readonly string[] names = { "vocals", "drums", "bass", "guitar", "piano", "other" };
}
