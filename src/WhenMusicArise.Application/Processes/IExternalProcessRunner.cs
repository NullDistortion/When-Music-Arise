namespace WhenMusicArise.Application.Processes;

/// <summary>
/// Ejecuta procesos externos con salida redirigida y cancelación del árbol de
/// procesos. Se usa para el motor de descarga; no abre herramientas de escritorio.
/// </summary>
public interface IExternalProcessRunner
{
    Task<ExternalProcessResult> RunAsync(
        ExternalProcessRequest request,
        Action<string>? onStandardOutputLine = null,
        CancellationToken cancellationToken = default);
}
