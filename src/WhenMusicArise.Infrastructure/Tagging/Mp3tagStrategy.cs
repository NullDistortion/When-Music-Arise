using WhenMusicArise.Application.Processes;
using WhenMusicArise.Domain.Contracts;

namespace WhenMusicArise.Infrastructure.Tagging;

/// <summary>
/// Abre Mp3tag apuntando a la carpeta de descargas mediante <c>/fp:</c>.
/// </summary>
public sealed class Mp3tagStrategy : IAudioTaggerStrategy
{
    private readonly IExternalProcessLauncher _processLauncher;

    public Mp3tagStrategy(IExternalProcessLauncher processLauncher)
    {
        _processLauncher = processLauncher
            ?? throw new ArgumentNullException(nameof(processLauncher));
    }

    public string Id => TaggerStrategyIds.Mp3tag;

    public string DisplayName => "Mp3tag";

    public bool IsAvailable(string configuredPath) =>
        TaggerLaunchSupport.ExecutableExists(configuredPath);

    public Task LaunchAsync(
        string executablePath,
        string targetDirectory,
        IReadOnlyList<string> completedFiles,
        CancellationToken cancellationToken)
    {
        var executable = TaggerLaunchSupport.GetExecutablePath(executablePath);
        var directory = TaggerLaunchSupport.GetTargetDirectory(targetDirectory);

        return TaggerLaunchSupport.LaunchExternalAsync(
            _processLauncher,
            executable,
            [$"/fp:{directory}"],
            cancellationToken);
    }
}
