namespace WhenMusicArise.Application.Processes;

/// <summary>
/// Resultado de ejecutar un proceso externo redirigido.
/// </summary>
public sealed record ExternalProcessResult(
    int ExitCode,
    string StandardOutput,
    string StandardError,
    bool WasCanceled);
