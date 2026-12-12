using WhenMusicArise.Domain.Entities;

namespace WhenMusicArise.Application.Settings;

/// <summary>
/// Casos de uso de configuración: carga, guardado, migración de carpeta y
/// restablecimiento de fábrica.
/// </summary>
public interface IAppSettingsService
{
    /// <summary>Carpeta de configuración estándar del sistema operativo.</summary>
    string DefaultConfigDirectory { get; }

    Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Indica si el usuario ya completó el primer guardado de configuración.</summary>
    Task<bool> HasSavedSettingsAsync(CancellationToken cancellationToken = default);

    Task<string> GetActiveConfigDirectoryAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda los ajustes. Si <paramref name="configDirectory"/> tiene valor, la
    /// configuración se migra a esa carpeta; si está vacío, se vuelve a la
    /// carpeta predeterminada.
    /// </summary>
    /// <returns>Carpeta de configuración activa después del guardado.</returns>
    Task<string> SaveAsync(
        AppSettings settings,
        string? configDirectory,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Guarda los ajustes en la carpeta activa sin modificar el puntero de
    /// configuración. Se usa para preferencias que cambian desde otras vistas.
    /// </summary>
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default);

    /// <summary>
    /// Borra los ajustes de la carpeta activa, elimina el puntero de
    /// configuración y devuelve los valores de fábrica.
    /// </summary>
    Task<AppSettings> ResetAllAsync(CancellationToken cancellationToken = default);
}
