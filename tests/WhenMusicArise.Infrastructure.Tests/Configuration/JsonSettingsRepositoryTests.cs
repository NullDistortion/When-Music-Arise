using System.Text.Json;
using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;
using WhenMusicArise.Infrastructure.Configuration;

namespace WhenMusicArise.Infrastructure.Tests.Configuration;

public sealed class JsonSettingsRepositoryTests : IDisposable
{
    private readonly string _rootDirectory;
    private readonly string _configDirectory;
    private readonly string _musicDirectory;
    private readonly StubConfigPathResolver _configPathResolver;
    private readonly JsonSettingsRepository _repository;

    public JsonSettingsRepositoryTests()
    {
        _rootDirectory = Path.Combine(
            Path.GetTempPath(),
            "when-music-arise-tests",
            Guid.NewGuid().ToString("N"));

        _configDirectory = Path.Combine(_rootDirectory, "config");
        _musicDirectory = Path.Combine(_rootDirectory, "Music");

        Directory.CreateDirectory(_configDirectory);
        Directory.CreateDirectory(_musicDirectory);

        _configPathResolver = new StubConfigPathResolver(_configDirectory);
        _repository = new JsonSettingsRepository(_configPathResolver, _musicDirectory);
    }

    [Fact]
    public async Task LoadAsync_returns_defaults_when_file_does_not_exist()
    {
        var settings = await _repository.LoadAsync();

        Assert.Equal(_musicDirectory, settings.DownloadDirectory);
        Assert.Equal(FileNamingFormat.ArtistAndTrack, settings.NamingFormat);
        Assert.Equal(string.Empty, settings.TaggerExecutablePath);
        Assert.Equal(string.Empty, settings.SelectedTaggerId);
        Assert.Null(settings.UserDisplayName);
        Assert.True(settings.ShowWelcomeGreeting);
        Assert.Equal(PreferredAuthMode.Anonymous, settings.PreferredAuthMode);
        Assert.Null(settings.BrowserForCookies);
        Assert.Null(settings.CookiesFilePath);
        Assert.Equal(AudioQualityTier.Maximum, settings.PreferredQualityTier);
        Assert.Equal(AudioOutputFormat.Mp3, settings.PreferredOutputFormat);
    }

    [Fact]
    public async Task SaveAsync_then_LoadAsync_round_trips_all_values()
    {
        var original = new AppSettings
        {
            DownloadDirectory = Path.Combine(_rootDirectory, "Downloads"),
            NamingFormat = FileNamingFormat.ArtistTrackAndAlbum,
            TaggerExecutablePath = Path.Combine(_rootDirectory, "picard.exe"),
            SelectedTaggerId = "musicbrainz-picard",
            UserDisplayName = "  Ada Lovelace  ",
            ShowWelcomeGreeting = false,
            PreferredAuthMode = PreferredAuthMode.CookiesFile,
            BrowserForCookies = "firefox",
            CookiesFilePath = Path.Combine(_rootDirectory, "cookies.txt"),
            PreferredQualityTier = AudioQualityTier.Balanced,
            PreferredOutputFormat = AudioOutputFormat.NativeBest
        };

        await _repository.SaveAsync(original);
        var loaded = await _repository.LoadAsync();

        Assert.Equal(original.DownloadDirectory, loaded.DownloadDirectory);
        Assert.Equal(FileNamingFormat.ArtistTrackAndAlbum, loaded.NamingFormat);
        Assert.Equal(original.TaggerExecutablePath, loaded.TaggerExecutablePath);
        Assert.Equal(original.SelectedTaggerId, loaded.SelectedTaggerId);
        Assert.Equal("Ada Lovelace", loaded.UserDisplayName);
        Assert.False(loaded.ShowWelcomeGreeting);
        Assert.Equal(PreferredAuthMode.CookiesFile, loaded.PreferredAuthMode);
        Assert.Equal("firefox", loaded.BrowserForCookies);
        Assert.Equal(original.CookiesFilePath, loaded.CookiesFilePath);
        Assert.Equal(AudioQualityTier.Balanced, loaded.PreferredQualityTier);
        Assert.Equal(AudioOutputFormat.NativeBest, loaded.PreferredOutputFormat);
    }

    [Fact]
    public async Task LoadAsync_recovers_defaults_from_malformed_json()
    {
        var filePath = Path.Combine(_configDirectory, JsonSettingsRepository.FileName);
        await File.WriteAllTextAsync(filePath, "{ esto no es un objeto JSON valido ");

        var settings = await _repository.LoadAsync();

        Assert.Equal(_musicDirectory, settings.DownloadDirectory);
        Assert.Equal(FileNamingFormat.ArtistAndTrack, settings.NamingFormat);
        Assert.True(settings.ShowWelcomeGreeting);
        Assert.Equal(PreferredAuthMode.Anonymous, settings.PreferredAuthMode);
    }

    [Fact]
    public async Task SaveAsync_replaces_empty_download_directory_with_music_default()
    {
        var settings = new AppSettings
        {
            DownloadDirectory = "   ",
            TaggerExecutablePath = ""
        };

        await _repository.SaveAsync(settings);
        var loaded = await _repository.LoadAsync();

        Assert.Equal(_musicDirectory, loaded.DownloadDirectory);

        var json = await File.ReadAllTextAsync(
            Path.Combine(_configDirectory, JsonSettingsRepository.FileName));

        using var document = JsonDocument.Parse(json);
        Assert.Equal(
            _musicDirectory,
            document.RootElement.GetProperty("downloadDirectory").GetString());
        Assert.Equal(
            "anonymous",
            document.RootElement.GetProperty("preferredAuthMode").GetString());
        Assert.True(File.Exists(Path.Combine(_configDirectory, JsonSettingsRepository.FileName)));
        Assert.False(File.Exists(
            Path.Combine(_configDirectory, JsonSettingsRepository.FileName + ".tmp")));
    }

    [Fact]
    public async Task ResetAllAsync_deletes_settings_and_returns_defaults_on_next_load()
    {
        await _repository.SaveAsync(new AppSettings
        {
            DownloadDirectory = Path.Combine(_rootDirectory, "Downloads"),
            UserDisplayName = "Temporal"
        });

        await _repository.ResetAllAsync();
        var loaded = await _repository.LoadAsync();

        Assert.False(File.Exists(
            Path.Combine(_configDirectory, JsonSettingsRepository.FileName)));
        Assert.Equal(_musicDirectory, loaded.DownloadDirectory);
        Assert.Null(loaded.UserDisplayName);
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

    private sealed class StubConfigPathResolver(string activeDirectory) : IConfigPathResolver
    {
        public string DefaultDirectory => activeDirectory;

        public string PointerFilePath => Path.Combine(activeDirectory, "config_dir.txt");

        public Task<string> ResolveActiveDirectoryAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(activeDirectory);

        public Task<string> SetActiveDirectoryAsync(
            string directory,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(directory);

        public Task<string> ResetToDefaultAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(activeDirectory);
    }
}
