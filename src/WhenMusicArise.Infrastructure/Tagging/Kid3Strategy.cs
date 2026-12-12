using WhenMusicArise.Application.Processes;
using WhenMusicArise.Domain.Contracts;

namespace WhenMusicArise.Infrastructure.Tagging;

/// <summary>
/// Abre Kid3 con la lista de pistas completadas o con la carpeta de descargas.
/// </summary>
public sealed class Kid3Strategy : IAudioTaggerStrategy
{
    private readonly IExternalProcessLauncher _processLauncher;

    public Kid3Strategy(IExternalProcessLauncher processLauncher)
    {
        _processLauncher = processLauncher
            ?? throw new ArgumentNullException(nameof(processLauncher));
    }

    public string Id => TaggerStrategyIds.Kid3;

    public string DisplayName => "Kid3";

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
