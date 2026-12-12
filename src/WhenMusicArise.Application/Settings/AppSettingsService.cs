using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;

namespace WhenMusicArise.Application.Settings;

public sealed class AppSettingsService : IAppSettingsService
{
    private readonly ISettingsRepository _settingsRepository;
    private readonly IConfigPathResolver _configPathResolver;

    public AppSettingsService(
        ISettingsRepository settingsRepository,
        IConfigPathResolver configPathResolver)
    {
        _settingsRepository = settingsRepository ?? throw new ArgumentNullException(nameof(settingsRepository));
        _configPathResolver = configPathResolver ?? throw new ArgumentNullException(nameof(configPathResolver));
    }

    public string DefaultConfigDirectory => _configPathResolver.DefaultDirectory;

    public Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default) =>
        _settingsRepository.LoadAsync(cancellationToken);

    public Task<bool> HasSavedSettingsAsync(CancellationToken cancellationToken = default) =>
        _settingsRepository.SettingsFileExistsAsync(cancellationToken);

    public Task<string> GetActiveConfigDirectoryAsync(CancellationToken cancellationToken = default) =>
        _configPathResolver.ResolveActiveDirectoryAsync(cancellationToken);

    public async Task<string> SaveAsync(
        AppSettings settings,
        string? configDirectory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (string.IsNullOrWhiteSpace(configDirectory))
        {
            await _configPathResolver.ResetToDefaultAsync(cancellationToken);
        }
        else
        {
            await _configPathResolver.SetActiveDirectoryAsync(configDirectory, cancellationToken);
        }

        // El repositorio resuelve siempre la carpeta activa; si existe una
        // variable de entorno, esta conserva la prioridad.
        await _settingsRepository.SaveAsync(settings, cancellationToken);
        return await _configPathResolver.ResolveActiveDirectoryAsync(cancellationToken);
    }

    public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return _settingsRepository.SaveAsync(settings, cancellationToken);
    }

    public async Task<AppSettings> ResetAllAsync(CancellationToken cancellationToken = default)
    {
        // 1) Borra los ajustes de la carpeta activa (puede ser una carpeta personalizada).
        await _settingsRepository.ResetAllAsync(cancellationToken);

        // 2) Elimina el puntero para volver a la ubicación predeterminada.
        await _configPathResolver.ResetToDefaultAsync(cancellationToken);

        // 3) Borra posibles ajustes antiguos que quedasen en la carpeta predeterminada.
        await _settingsRepository.ResetAllAsync(cancellationToken);

        return await _settingsRepository.LoadAsync(cancellationToken);
    }
}
