using StemMix.Models;
using StemMix.Services;

namespace StemMix.Controllers;

public sealed class StemMixController : IDisposable
{
    public StemMixController(
        ProjectService? projectService = null,
        PlaylistService? playlistService = null,
        StemCacheService? cacheService = null,
        AppSettingsService? appSettingsService = null)
    {
        Projects = projectService ?? new ProjectService();
        Playlists = playlistService ?? new PlaylistService(Projects.WorkspacePath);
        Cache = cacheService ?? new StemCacheService();
        AppSettings = appSettingsService ?? new AppSettingsService();
    }

    public ProjectService Projects { get; }
    public PlaylistService Playlists { get; }
    public StemCacheService Cache { get; }
    public AppSettingsService AppSettings { get; }

    public IReadOnlyList<StemTrack>? Stems { get; private set; }
    public StemMixerService? Mixer { get; private set; }
    public string? InputPath { get; private set; }
    public string? CurrentProjectDirectory { get; private set; }
    public bool ProjectIsDirty { get; private set; }
    public bool WasPlaybackActive { get; set; }
    public bool IsSeparating { get; set; }
    public SavedProject? LastOpenedProject { get; private set; }

    public void SetStems(IReadOnlyList<StemTrack>? stems)
    {
        Stems = stems;
    }

    public void SetMixer(StemMixerService? mixer)
    {
        if (!ReferenceEquals(Mixer, mixer))
        {
            Mixer?.Dispose();
        }
        Mixer = mixer;
    }

    public void SetInputPath(string? inputPath)
    {
        InputPath = inputPath;
    }

    public void SetCurrentProjectDirectory(string? projectDirectory)
    {
        CurrentProjectDirectory = projectDirectory;
    }

    public void SetProjectDirty(bool isDirty)
    {
        if (isDirty)
        {
            MarkProjectDirty();
        }
        else
        {
            ProjectIsDirty = false;
        }
    }

    public void ImportAudio(string sourcePath)
    {
        DisposeMixer();
        Stems = null;
        InputPath = sourcePath;
        CurrentProjectDirectory = null;
        ProjectIsDirty = false;
        WasPlaybackActive = false;
    }

    public bool SaveCurrentProject()
    {
        if (Stems is null || InputPath is null || CurrentProjectDirectory is null)
        {
            return false;
        }

        Projects.SaveProject(
            CurrentProjectDirectory,
            InputPath,
            Stems,
            Mixer?.MasterVolume ?? 1.0f,
            Mixer?.PreampGainDb ?? 0.0f,
            Mixer?.EqualizerGainsDb ?? new float[10],
            Mixer?.EqualizerEnabled ?? true);
        ProjectIsDirty = false;
        return true;
    }

    public void OpenProject(string projectFile)
    {
        var fullProjectFile = Path.GetFullPath(projectFile);
        var projectDirectory = Path.GetDirectoryName(fullProjectFile)
            ?? throw new InvalidDataException("A pasta do projeto nao foi encontrada.");
        var savedProject = Projects.ReadProject(fullProjectFile);
        LastOpenedProject = savedProject;
        var source = Projects.ResolveProjectFile(projectDirectory, savedProject.SourceFile);
        if (!File.Exists(source))
        {
            throw new FileNotFoundException("O audio original salvo no projeto nao foi encontrado.", source);
        }

        var loadedStems = savedProject.Stems.Select(savedStem =>
        {
            var stemPath = Projects.ResolveProjectFile(projectDirectory, savedStem.FilePath);
            if (!File.Exists(stemPath))
            {
                throw new FileNotFoundException($"A faixa '{savedStem.Name}' nao foi encontrada.", stemPath);
            }

            return new StemTrack(savedStem.Name, stemPath)
            {
                Volume = Math.Clamp(savedStem.Volume, 0.0f, 2.0f),
                IsMuted = savedStem.IsMuted,
                IsSolo = savedStem.IsSolo
            };
        }).ToList();

        if (loadedStems.Select(stem => stem.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != 6)
        {
            throw new InvalidDataException("O projeto precisa conter seis faixas unicas.");
        }

        DisposeMixer();
        Stems = loadedStems;
        Mixer = new StemMixerService(Stems);
        Mixer.MasterVolume = Math.Clamp(savedProject.MasterVolume, 0.0f, 2.0f);
        Mixer.PreampGainDb = Math.Clamp(savedProject.PreampGainDb, -12.0f, 12.0f);
        Mixer.SetEqualizerGains(savedProject.GetEqualizerGains());
        Mixer.EqualizerEnabled = savedProject.EqualizerEnabled;
        InputPath = source;
        CurrentProjectDirectory = projectDirectory;
        ProjectIsDirty = false;
        WasPlaybackActive = false;

        Projects.TouchRecentProject(fullProjectFile);
    }

    public void PrepareSeparatedProject(IReadOnlyList<StemTrack> stems, string projectDirectory, string inputPath)
    {
        DisposeMixer();
        Stems = stems;
        CurrentProjectDirectory = projectDirectory;
        InputPath = inputPath;
        Mixer = new StemMixerService(Stems);
        ProjectIsDirty = false;
    }

    public void SetStemVolume(StemTrack stem, float volume)
    {
        stem.Volume = volume;
        Mixer?.ApplyMix();
        MarkProjectDirty();
    }

    public void SetStemMuted(StemTrack stem, bool isMuted)
    {
        stem.IsMuted = isMuted;
        Mixer?.ApplyMix();
        MarkProjectDirty();
    }

    public void SetStemSolo(StemTrack stem, bool isSolo)
    {
        stem.IsSolo = isSolo;
        Mixer?.ApplyMix();
        MarkProjectDirty();
    }

    public void SetMasterVolume(float volume)
    {
        if (Mixer is not null)
        {
            Mixer.MasterVolume = volume;
            MarkProjectDirty();
        }
    }

    public void SetEqualizer(float preampGainDb, IReadOnlyList<float> gains, bool enabled)
    {
        if (Mixer is null)
        {
            return;
        }

        Mixer.PreampGainDb = preampGainDb;
        Mixer.SetEqualizerGains(gains);
        Mixer.EqualizerEnabled = enabled;
        MarkProjectDirty();
    }

    public void MarkProjectDirty()
    {
        if (Stems is not null)
        {
            ProjectIsDirty = true;
        }
    }

    public void DisposeMixer()
    {
        Mixer?.Dispose();
        Mixer = null;
    }

    public void Dispose()
    {
        DisposeMixer();
    }
}
