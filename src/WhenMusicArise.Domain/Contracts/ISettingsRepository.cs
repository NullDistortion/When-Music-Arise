using WhenMusicArise.Domain.Entities;

namespace WhenMusicArise.Domain.Contracts;

/// <summary>
/// Persistencia de la configuración de la aplicación.
/// </summary>
public interface ISettingsRepository
{
    /// <summary>
    /// Carga los ajustes activos. Si el archivo no existe o está corrupto,
    /// devuelve valores predeterminados sin bloquear el arranque.
    /// </summary>
    Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Guarda los ajustes en la carpeta de configuración activa.</summary>
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default);

    /// <summary>Indica si ya existe un archivo de configuración guardado.</summary>
    Task<bool> SettingsFileExistsAsync(CancellationToken cancellationToken = default);

    /// <summary>Elimina los archivos JSON de configuración de la carpeta activa.</summary>
    Task ResetAllAsync(CancellationToken cancellationToken = default);
}
