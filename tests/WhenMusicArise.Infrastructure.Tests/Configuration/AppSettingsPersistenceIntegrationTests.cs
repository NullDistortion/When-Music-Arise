using WhenMusicArise.Application.Settings;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Infrastructure.Configuration;

namespace WhenMusicArise.Infrastructure.Tests.Configuration;

/// <summary>
/// Prueba de extremo a extremo de la persistencia real (sin dobles de prueba):
/// guardado, migración de carpeta y restablecimiento de fábrica.
/// </summary>
public sealed class AppSettingsPersistenceIntegrationTests : IDisposable
{
    private readonly string _rootDirectory;
    private readonly string _defaultConfigDirectory;
    private readonly string _customConfigDirectory;
    private readonly string _musicDirectory;
    private readonly SystemConfigPathResolver _pathResolver;
    private readonly JsonSettingsRepository _repository;
    private readonly AppSettingsService _service;

    public AppSettingsPersistenceIntegrationTests()
    {
        _rootDirectory = Path.Combine(
            Path.GetTempPath(),
            "when-music-arise-tests",
            Guid.NewGuid().ToString("N"));

        _defaultConfigDirectory = Path.Combine(_rootDirectory, "default-config");
        _customConfigDirectory = Path.Combine(_rootDirectory, "custom-config");
        _musicDirectory = Path.Combine(_rootDirectory, "Music");

        _pathResolver = new SystemConfigPathResolver(() => null, _defaultConfigDirectory);
        _repository = new JsonSettingsRepository(_pathResolver, _musicDirectory);
        _service = new AppSettingsService(_repository, _pathResolver);
    }

    [Fact]
    public async Task Saving_to_new_config_directory_migrates_settings_and_survives_restart()
    {
        var initial = new AppSettings
        {
            DownloadDirectory = _musicDirectory,
            UserDisplayName = "Ada"
        };

        Assert.False(await _service.HasSavedSettingsAsync());

        var defaultActive = await _service.SaveAsync(initial, configDirectory: null);
        Assert.Equal(Path.GetFullPath(_defaultConfigDirectory), defaultActive);
        Assert.True(await _service.HasSavedSettingsAsync());
        Assert.True(File.Exists(
            Path.Combine(_defaultConfigDirectory, JsonSettingsRepository.FileName)));

        var migrated = initial.Clone();
        migrated.UserDisplayName = "Grace";
        migrated.TaggerExecutablePath = Path.Combine(_rootDirectory, "picard.exe");

        var customActive = await _service.SaveAsync(migrated, _customConfigDirectory);

        Assert.Equal(Path.GetFullPath(_customConfigDirectory), customActive);
        Assert.True(File.Exists(
            Path.Combine(_customConfigDirectory, JsonSettingsRepository.FileName)));
        Assert.True(File.Exists(_pathResolver.PointerFilePath));

        // Simula un reinicio completo: nuevas instancias leen el puntero persistido.
        var restartedPathResolver = new SystemConfigPathResolver(() => null, _defaultConfigDirectory);
        var restartedRepository = new JsonSettingsRepository(restartedPathResolver, _musicDirectory);
        var restartedService = new AppSettingsService(restartedRepository, restartedPathResolver);

        var reloaded = await restartedService.LoadAsync();

        Assert.Equal("Grace", reloaded.UserDisplayName);
        Assert.Equal(migrated.TaggerExecutablePath, reloaded.TaggerExecutablePath);
        Assert.Equal(_musicDirectory, reloaded.DownloadDirectory);
        Assert.Equal(
            Path.GetFullPath(_customConfigDirectory),
            await restartedService.GetActiveConfigDirectoryAsync());
    }

    [Fact]
    public async Task Factory_reset_removes_files_and_pointer_and_returns_defaults()
    {
        await _service.SaveAsync(
            new AppSettings
            {
                DownloadDirectory = _musicDirectory,
                UserDisplayName = "Ada",
                ShowWelcomeGreeting = false
            },
            _customConfigDirectory);

        var settings = await _service.ResetAllAsync();

        Assert.False(await _service.HasSavedSettingsAsync());
        Assert.False(File.Exists(
            Path.Combine(_customConfigDirectory, JsonSettingsRepository.FileName)));
        Assert.False(File.Exists(_pathResolver.PointerFilePath));
        Assert.Equal(_musicDirectory, settings.DownloadDirectory);
        Assert.Equal(
            Path.GetFullPath(_defaultConfigDirectory),
            await _service.GetActiveConfigDirectoryAsync());
        Assert.Null(settings.UserDisplayName);
        Assert.True(settings.ShowWelcomeGreeting);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_rootDirectory))
            {
                Directory.Delete(_rootDirectory, recursive: true);
            }
        }
        catch (IOException)
        {
            // La limpieza de temporales no debe ocultar el resultado de la prueba.
        }
    }
}
