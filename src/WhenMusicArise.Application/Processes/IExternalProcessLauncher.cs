namespace WhenMusicArise.Application.Processes;

/// <summary>
/// Lanza procesos externos desacoplados del árbol de procesos de la aplicación.
/// </summary>
public interface IExternalProcessLauncher
{
    Task LaunchAsync(
        string executablePath,
        IReadOnlyList<string>? arguments = null,
        CancellationToken cancellationToken = default);
}
