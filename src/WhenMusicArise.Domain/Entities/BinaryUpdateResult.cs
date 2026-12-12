namespace WhenMusicArise.Domain.Entities;

/// <summary>
/// Resultado de descargar, verificar y promover un binario gestionado.
/// </summary>
public sealed record BinaryUpdateResult(
    bool Succeeded,
    string Message,
    string? Version = null,
    bool WasCanceled = false)
{
    public static BinaryUpdateResult Success(string version) =>
        new(true, $"Motor actualizado a la versión {version}.", version);

    public static BinaryUpdateResult Failure(string message) =>
        new(false, message);

    public static BinaryUpdateResult Canceled() =>
        new(false, "Actualización del motor cancelada.", Version: null, WasCanceled: true);
}
