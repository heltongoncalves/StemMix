using System.Security.Cryptography;
using System.Text.Json;
using StemMix.Models;

namespace StemMix.Services;

public sealed class ProjectService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string recentFile;

    public ProjectService(string? workspacePath = null)
    {
        WorkspacePath = workspacePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "StemMixWorkSpace");
        recentFile = Path.Combine(WorkspacePath, ".recent-projects.json");
    }

    public string WorkspacePath { get; }

    public WorkspaceProject PrepareForSeparation(string sourcePath)
    {
        var sourceHash = ComputeHash(sourcePath);
        var projectName = Path.GetFileNameWithoutExtension(sourcePath);
        var projectDirectory = Path.Combine(WorkspacePath, projectName);
        Directory.CreateDirectory(projectDirectory);

        var projectFile = Path.Combine(projectDirectory, "project.json");
        if (File.Exists(projectFile))
        {
            var saved = ReadProject(projectFile);
            if (!string.Equals(saved.SourceHash, sourceHash, StringComparison.OrdinalIgnoreCase))
            {
                throw new IOException(
                    $"Ja existe um projeto chamado '{projectName}' com outro audio. Renomeie o arquivo de origem antes de separar.");
            }

            var existingSource = ResolveProjectFile(projectDirectory, saved.SourceFile);
            if (File.Exists(existingSource))
            {
                return new WorkspaceProject(projectName, projectDirectory, existingSource);
            }
        }

        var destination = Path.Combine(projectDirectory, Path.GetFileName(sourcePath));
        if (!string.Equals(Path.GetFullPath(sourcePath), Path.GetFullPath(destination),
                StringComparison.OrdinalIgnoreCase))
        {
            if (File.Exists(destination) &&
                !string.Equals(ComputeHash(destination), sourceHash, StringComparison.OrdinalIgnoreCase))
            {
                throw new IOException(
                    $"Ja existe um arquivo diferente chamado '{Path.GetFileName(destination)}' na pasta do projeto.");
            }

            if (!File.Exists(destination))
            {
                File.Copy(sourcePath, destination);
            }
        }

        return new WorkspaceProject(projectName, projectDirectory, destination);
    }

    public void SaveProject(
        string projectDirectory,
        string sourcePath,
        IReadOnlyList<StemTrack> stems,
        float masterVolume,
        float preampGainDb,
        IReadOnlyList<float> equalizerGainsDb,
        bool equalizerEnabled)
    {
        if (equalizerGainsDb.Count != 10)
        {
            throw new InvalidDataException("O projeto deve conter os ganhos das dez bandas do equalizador.");
        }

        Directory.CreateDirectory(projectDirectory);
        var projectName = Path.GetFileName(projectDirectory);
        var sourceDestination = Path.Combine(projectDirectory, Path.GetFileName(sourcePath));
        if (!string.Equals(Path.GetFullPath(sourcePath), Path.GetFullPath(sourceDestination),
                StringComparison.OrdinalIgnoreCase))
        {
            if (!File.Exists(sourceDestination))
            {
                File.Copy(sourcePath, sourceDestination);
            }
            else if (!string.Equals(ComputeHash(sourceDestination), ComputeHash(sourcePath),
                         StringComparison.OrdinalIgnoreCase))
            {
                throw new IOException($"O arquivo de audio salvo em '{projectDirectory}' foi alterado.");
            }
        }

        var project = new SavedProject
        {
            ProjectName = projectName,
            SourceFile = Path.GetRelativePath(projectDirectory, sourceDestination),
            SourceHash = ComputeHash(sourceDestination),
            MasterVolume = Math.Clamp(masterVolume, 0.0f, 2.0f),
            PreampGainDb = Math.Clamp(preampGainDb, -12.0f, 12.0f),
            EqualizerEnabled = equalizerEnabled,
            EqualizerGainsDb = equalizerGainsDb
                .Select(gain => Math.Clamp(gain, -12.0f, 12.0f)).ToList(),
            LowGainDb = Average(equalizerGainsDb.Take(3)),
            MidGainDb = Average(equalizerGainsDb.Skip(3).Take(4)),
            HighGainDb = Average(equalizerGainsDb.Skip(7).Take(3)),
            LastSavedUtc = DateTime.UtcNow,
            LastOpenedUtc = DateTime.UtcNow,
            Stems = stems.Select(stem => new SavedStem
            {
                Name = stem.Name,
                FilePath = Path.GetRelativePath(projectDirectory, stem.FilePath),
                Volume = Math.Clamp(stem.Volume, 0.0f, 2.0f),
                IsMuted = stem.IsMuted,
                IsSolo = stem.IsSolo
            }).ToList()
        };

        WriteProject(projectDirectory, project);
        TouchRecentProject(Path.Combine(projectDirectory, "project.json"));
    }

    public SavedProject ReadProject(string projectFile)
    {
        using var stream = File.OpenRead(projectFile);
        var project = JsonSerializer.Deserialize<SavedProject>(stream)
            ?? throw new InvalidDataException($"O arquivo de projeto esta vazio: '{projectFile}'.");

        if (string.IsNullOrWhiteSpace(project.ProjectName) ||
            string.IsNullOrWhiteSpace(project.SourceFile) ||
            project.Stems is not { Count: 6 } ||
            project.EqualizerGainsDb is { Count: not 0 and not 10 })
        {
            throw new InvalidDataException($"O arquivo de projeto e invalido: '{projectFile}'.");
        }

        return project;
    }

    public string ResolveProjectFile(string projectDirectory, string relativePath)
    {
        var resolved = Path.GetFullPath(Path.Combine(projectDirectory, relativePath));
        var root = Path.GetFullPath(projectDirectory)
            .TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!resolved.StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("O projeto contem um caminho de arquivo fora da pasta do projeto.");
        }

        return resolved;
    }

    public string? FindProjectForAudio(string sourcePath)
    {
        var directory = Path.Combine(WorkspacePath, Path.GetFileNameWithoutExtension(sourcePath));
        var projectFile = Path.Combine(directory, "project.json");
        if (!File.Exists(projectFile))
        {
            return null;
        }

        var project = ReadProject(projectFile);
        return string.Equals(project.SourceHash, ComputeHash(sourcePath), StringComparison.OrdinalIgnoreCase)
            ? projectFile
            : null;
    }

    public IReadOnlyList<string> GetRecentProjects()
    {
        if (!File.Exists(recentFile))
        {
            return Array.Empty<string>();
        }

        using var stream = File.OpenRead(recentFile);
        var projects = JsonSerializer.Deserialize<List<string>>(stream)
            ?? throw new InvalidDataException($"A lista de projetos recentes esta invalida: '{recentFile}'.");
        return projects.Where(File.Exists).Take(20).ToList();
    }

    public void TouchRecentProject(string projectFile)
    {
        Directory.CreateDirectory(WorkspacePath);
        var projects = GetRecentProjects()
            .Where(path => !string.Equals(Path.GetFullPath(path), Path.GetFullPath(projectFile),
                StringComparison.OrdinalIgnoreCase))
            .ToList();
        projects.Insert(0, Path.GetFullPath(projectFile));
        File.WriteAllText(recentFile, JsonSerializer.Serialize(projects.Take(20), JsonOptions));
    }

    public string GetProjectFilePath(string projectDirectory) =>
        Path.Combine(projectDirectory, "project.json");

    public static string ComputeHash(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static void WriteProject(string projectDirectory, SavedProject project)
    {
        var path = Path.Combine(projectDirectory, "project.json");
        var temporaryPath = path + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(project, JsonOptions));
        File.Move(temporaryPath, path, true);
    }

    private static float Average(IEnumerable<float> gains)
    {
        var values = gains.ToArray();
        return values.Length == 0 ? 0.0f : Math.Clamp(values.Average(), -12.0f, 12.0f);
    }
}
