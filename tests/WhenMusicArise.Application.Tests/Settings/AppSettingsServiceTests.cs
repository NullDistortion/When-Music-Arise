using WhenMusicArise.Application.Settings;
using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Application.Tests.Settings;

public sealed class AppSettingsServiceTests
{
    [Fact]
    public async Task SaveAsync_when_config_directory_changes_migrates_settings_to_new_directory()
    {
        var repository = new FakeSettingsRepository();
        var pathResolver = new FakeConfigPathResolver("default-config");
        var service = new AppSettingsService(repository, pathResolver);
        var settings = new AppSettings
        {
            DownloadDirectory = "D:\\Music",
            UserDisplayName = "Ada"
        };

        var activeDirectory = await service.SaveAsync(settings, "custom-config");

        Assert.Equal("custom-config", activeDirectory);
        Assert.Equal(1, pathResolver.SetActiveCalls);
        Assert.Equal(0, pathResolver.ResetCalls);
        Assert.Equal(1, repository.SaveCalls);
        Assert.Equal("D:\\Music", repository.StoredSettings.DownloadDirectory);
        Assert.Equal("Ada", repository.StoredSettings.UserDisplayName);
    }

    [Fact]
    public async Task SaveAsync_with_empty_config_directory_resets_pointer_to_default()
    {
        var repository = new FakeSettingsRepository();
        var pathResolver = new FakeConfigPathResolver("default-config")
        {
            ActiveDirectory = "custom-config"
        };
        var service = new AppSettingsService(repository, pathResolver);

        var activeDirectory = await service.SaveAsync(new AppSettings(), "   ");

        Assert.Equal("default-config", activeDirectory);
        Assert.Equal(1, pathResolver.ResetCalls);
        Assert.Equal(0, pathResolver.SetActiveCalls);
        Assert.Equal(1, repository.SaveCalls);
    }

    [Fact]
    public async Task SaveAsync_without_config_directory_saves_to_active_location()
    {
        var repository = new FakeSettingsRepository();
        var pathResolver = new FakeConfigPathResolver("default-config");
        var service = new AppSettingsService(repository, pathResolver);
        var settings = new AppSettings
        {
            DownloadDirectory = "D:\\Music",
            NamingFormat = FileNamingFormat.TrackOnly
        };

        await service.SaveAsync(settings);

        Assert.Equal(1, repository.SaveCalls);
        Assert.Equal(0, pathResolver.SetActiveCalls);
        Assert.Equal(0, pathResolver.ResetCalls);
        Assert.Equal("D:\\Music", repository.StoredSettings.DownloadDirectory);
        Assert.Equal(FileNamingFormat.TrackOnly, repository.StoredSettings.NamingFormat);
    }

    [Fact]
    public async Task ResetAllAsync_clears_active_and_default_settings_and_returns_factory_values()
    {
        var repository = new FakeSettingsRepository
        {
            StoredSettings = new AppSettings
            {
                DownloadDirectory = "D:\\Music",
                UserDisplayName = "Ada",
                PreferredAuthMode = PreferredAuthMode.BrowserCookies
            }
        };
        var pathResolver = new FakeConfigPathResolver("default-config")
        {
            ActiveDirectory = "custom-config"
        };
        var service = new AppSettingsService(repository, pathResolver);

        var settings = await service.ResetAllAsync();

        Assert.Equal(2, repository.ResetCalls);
        Assert.Equal(1, pathResolver.ResetCalls);
        Assert.Equal("default-config", pathResolver.ActiveDirectory);
        Assert.Null(settings.UserDisplayName);
        Assert.Equal(PreferredAuthMode.Anonymous, settings.PreferredAuthMode);
    }

    [Fact]
    public async Task GetActiveConfigDirectoryAsync_returns_resolver_value()
    {
        var repository = new FakeSettingsRepository();
        var pathResolver = new FakeConfigPathResolver("default-config")
        {
            ActiveDirectory = "custom-config"
        };
        var service = new AppSettingsService(repository, pathResolver);

        var activeDirectory = await service.GetActiveConfigDirectoryAsync();

        Assert.Equal("custom-config", activeDirectory);
        Assert.Equal("default-config", service.DefaultConfigDirectory);
    }

    [Fact]
    public async Task HasSavedSettingsAsync_delegates_to_repository()
    {
        var repository = new FakeSettingsRepository { SettingsFileExists = true };
        var service = new AppSettingsService(
            repository,
            new FakeConfigPathResolver("default-config"));

        Assert.True(await service.HasSavedSettingsAsync());

        repository.SettingsFileExists = false;

        Assert.False(await service.HasSavedSettingsAsync());
    }

    private sealed class FakeSettingsRepository : ISettingsRepository
    {
        public AppSettings StoredSettings { get; set; } = new();

        public bool SettingsFileExists { get; set; }

        public int SaveCalls { get; private set; }

        public int ResetCalls { get; private set; }

        public Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(StoredSettings.Clone());

        public Task<bool> SettingsFileExistsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(SettingsFileExists);

        public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
        {
            StoredSettings = settings.Clone();
            SettingsFileExists = true;
            SaveCalls++;
            return Task.CompletedTask;
        }

        public Task ResetAllAsync(CancellationToken cancellationToken = default)
        {
            StoredSettings = new AppSettings
            {
                PreferredAuthMode = PreferredAuthMode.Anonymous,
                ShowWelcomeGreeting = true
            };
            SettingsFileExists = false;
            ResetCalls++;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeConfigPathResolver : IConfigPathResolver
    {
        private readonly string _defaultDirectory;

        public FakeConfigPathResolver(string defaultDirectory)
        {
            _defaultDirectory = defaultDirectory;
            ActiveDirectory = defaultDirectory;
        }

        public string DefaultDirectory => _defaultDirectory;

        public string PointerFilePath => Path.Combine(_defaultDirectory, "config_dir.txt");

        public string ActiveDirectory { get; set; }

        public int SetActiveCalls { get; private set; }

        public int ResetCalls { get; private set; }

        public Task<string> ResolveActiveDirectoryAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(ActiveDirectory);

        public Task<string> SetActiveDirectoryAsync(
            string directory,
            CancellationToken cancellationToken = default)
        {
            ActiveDirectory = directory;
            SetActiveCalls++;
            return Task.FromResult(directory);
        }

        public Task<string> ResetToDefaultAsync(CancellationToken cancellationToken = default)
        {
            ActiveDirectory = _defaultDirectory;
            ResetCalls++;
            return Task.FromResult(_defaultDirectory);
        }
    }
}
