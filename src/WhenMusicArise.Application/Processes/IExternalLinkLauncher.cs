namespace WhenMusicArise.Application.Processes;

/// <summary>
/// Abre enlaces en el navegador predeterminado del sistema.
/// </summary>
public interface IExternalLinkLauncher
{
    Task OpenAsync(Uri uri, CancellationToken cancellationToken = default);
}
