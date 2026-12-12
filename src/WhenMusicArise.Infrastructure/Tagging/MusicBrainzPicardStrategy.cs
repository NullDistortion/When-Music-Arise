using WhenMusicArise.Application.Processes;
using WhenMusicArise.Domain.Contracts;

namespace WhenMusicArise.Infrastructure.Tagging;

/// <summary>
/// Abre MusicBrainz Picard con los archivos recién descargados o, si no hay
/// archivos concretos, con la carpeta de descargas.
/// </summary>
public sealed class MusicBrainzPicardStrategy : IAudioTaggerStrategy
{
    private readonly IExternalProcessLauncher _processLauncher;

    public MusicBrainzPicardStrategy(IExternalProcessLauncher processLauncher)
    {
        _processLauncher = processLauncher
            ?? throw new ArgumentNullException(nameof(processLauncher));
    }

    public string Id => TaggerStrategyIds.MusicBrainzPicard;

    public string DisplayName => "MusicBrainz Picard";

    public bool IsAvailable(string configuredPath) =>
        TaggerLaunchSupport.ExecutableExists(configuredPath);

    public Task LaunchAsync(
        string executablePath,
        string targetDirectory,
        IReadOnlyList<string> completedFiles,
        CancellationToken cancellationToken)
    {
        var executable = TaggerLaunchSupport.GetExecutablePath(executablePath);
        var arguments = TaggerLaunchSupport.GetFilesOrDirectory(targetDirectory, completedFiles);

        return TaggerLaunchSupport.LaunchExternalAsync(
            _processLauncher,
            executable,
            arguments,
            cancellationToken);
    }
}
