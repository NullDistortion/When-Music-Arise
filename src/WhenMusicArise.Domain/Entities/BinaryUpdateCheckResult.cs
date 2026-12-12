namespace WhenMusicArise.Domain.Entities;

/// <summary>
/// Resultado de una consulta de actualizaciones del motor de descarga.
/// </summary>
public sealed record BinaryUpdateCheckResult(
    bool IsUpdateAvailable,
    bool IsInstalled,
    bool WasSkipped,
    bool NotModified,
    string? InstalledVersion,
    string? LatestVersion,
    DateTimeOffset? CheckedAtUtc,
    string? ErrorMessage)
{
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
}
