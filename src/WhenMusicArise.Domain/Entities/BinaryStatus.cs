using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Domain.Entities;

/// <summary>
/// Estado de un ejecutable gestionado o detectado en el sistema.
/// </summary>
public sealed record BinaryStatus(
    BinaryKind Kind,
    string DisplayName,
    bool IsInstalled,
    string? Version,
    string? FilePath)
{
    public string StateLabel => IsInstalled ? "Instalado" : "Faltante";
}
