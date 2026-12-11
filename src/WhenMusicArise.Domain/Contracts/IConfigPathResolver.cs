namespace WhenMusicArise.Domain.Contracts;

/// <summary>
/// Resuelve la carpeta de configuración activa y permite redirigirla.
/// Prioridad: variable de entorno <c>WMA_CONFIG_DIR</c> &gt; archivo puntero
/// <c>config_dir.txt</c> &gt; carpeta predeterminada del sistema operativo.
/// </summary>
public interface IConfigPathResolver
{
    /// <summary>Carpeta estándar del SO para la configuración de la app.</summary>
    string DefaultDirectory { get; }

    /// <summary>Ruta completa del archivo puntero dentro de la carpeta predeterminada.</summary>
    string PointerFilePath { get; }

    /// <summary>Devuelve la carpeta activa, creándola si no existe.</summary>
    Task<string> ResolveActiveDirectoryAsync(CancellationToken cancellationToken = default);

    /// <summary>Redirige la configuración escribiendo el archivo puntero.</summary>
    Task<string> SetActiveDirectoryAsync(string directory, CancellationToken cancellationToken = default);

    /// <summary>Elimina el archivo puntero y vuelve a la ubicación predeterminada.</summary>
    Task<string> ResetToDefaultAsync(CancellationToken cancellationToken = default);
}
