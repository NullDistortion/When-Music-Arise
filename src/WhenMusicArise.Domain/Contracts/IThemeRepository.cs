using WhenMusicArise.Domain.Entities;

namespace WhenMusicArise.Domain.Contracts;

/// <summary>
/// Persistencia del tema visual en la carpeta de configuración activa.
/// </summary>
public interface IThemeRepository
{
    Task<ThemeDefinition> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(ThemeDefinition theme, CancellationToken cancellationToken = default);
}
