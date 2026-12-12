namespace WhenMusicArise.Application.Processes;

/// <summary>
/// Solicitud genérica para ejecutar un proceso externo redirigido.
/// </summary>
public sealed record ExternalProcessRequest(
    string ExecutablePath,
    IReadOnlyList<string> Arguments,
    string? WorkingDirectory = null);
