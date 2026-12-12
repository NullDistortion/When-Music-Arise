using WhenMusicArise.Application.Theming;
using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;
using WhenMusicArise.Infrastructure.Configuration;

namespace WhenMusicArise.Infrastructure.Tests.Configuration;

public sealed class JsonThemeRepositoryTests : IDisposable
{
    private readonly string _rootDirectory;
    private readonly string _configDirectory;
    private readonly JsonThemeRepository _repository;

    public JsonThemeRepositoryTests()
    {
        _rootDirectory = Path.Combine(
            Path.GetTempPath(),
            "when-music-arise-theme-tests",
            Guid.NewGuid().ToString("N"));
        _configDirectory = Path.Combine(_rootDirectory, "config");
        Directory.CreateDirectory(_configDirectory);

        _repository = new JsonThemeRepository(new StubConfigPathResolver(_configDirectory));
    }

    [Fact]
    public async Task LoadAsync_returns_default_preset_when_file_is_missing()
    {
        var theme = await _repository.LoadAsync();

        Assert.Equal(ThemePresetCatalog.DefaultPresetName, theme.PresetName);
        Assert.Equal("#282A36", theme.WindowBackgroundHex);
        Assert.Equal(AppLayoutMode.Standard, theme.LayoutMode);
    }

    [Fact]
    public async Task SaveAsync_and_LoadAsync_round_trip_all_tokens()
    {
        var theme = new ThemeDefinition
        {
            PresetName = "Personalizado",
            WindowBackgroundHex = "#101020",
            SurfaceBackgroundHex = "#202030",
            PrimaryButtonHex = "#FF2E88",
            AccentHex = "#C6FF00",
            PrimaryTextHex = "#F5F5F0",
            SecondaryTextHex = "#A8A8B3",
            FontFamily = "Consolas",
            CornerRadius = 4,
            LayoutMode = AppLayoutMode.BentoGrid,
            EnableGlassEffect = true
        };

        await _repository.SaveAsync(theme);
        var loaded = await _repository.LoadAsync();

        Assert.Equal(theme.PresetName, loaded.PresetName);
        Assert.Equal(theme.WindowBackgroundHex, loaded.WindowBackgroundHex);
        Assert.Equal(theme.SurfaceBackgroundHex, loaded.SurfaceBackgroundHex);
        Assert.Equal(theme.PrimaryButtonHex, loaded.PrimaryButtonHex);
        Assert.Equal(theme.AccentHex, loaded.AccentHex);
        Assert.Equal(theme.PrimaryTextHex, loaded.PrimaryTextHex);
        Assert.Equal(theme.SecondaryTextHex, loaded.SecondaryTextHex);
        Assert.Equal(theme.FontFamily, loaded.FontFamily);
        Assert.Equal(theme.CornerRadius, loaded.CornerRadius);
        Assert.Equal(AppLayoutMode.BentoGrid, loaded.LayoutMode);
        Assert.True(loaded.EnableGlassEffect);
        Assert.False(File.Exists(
            Path.Combine(_configDirectory, JsonThemeRepository.FileName + ".tmp")));
    }

    [Fact]
    public async Task LoadAsync_recovers_defaults_from_malformed_json()
    {
        await File.WriteAllTextAsync(
            Path.Combine(_configDirectory, JsonThemeRepository.FileName),
            "{ esto no es un tema valido ");

        var theme = await _repository.LoadAsync();

        Assert.Equal(ThemePresetCatalog.DefaultPresetName, theme.PresetName);
        Assert.Equal("#282A36", theme.WindowBackgroundHex);
    }

    [Fact]
    public async Task SaveAsync_normalizes_invalid_colors_and_clamps_radius()
    {
        var theme = new ThemeDefinition
        {
            PresetName = "Personalizado",
            WindowBackgroundHex = "azul",
            PrimaryTextHex = "no-es-color",
            CornerRadius = 200
        };

        await _repository.SaveAsync(theme);
        var loaded = await _repository.LoadAsync();

        Assert.Equal("#282A36", loaded.WindowBackgroundHex);
        Assert.Equal("#F8F8F2", loaded.PrimaryTextHex);
        Assert.Equal(ThemeNormalizer.MaximumCornerRadius, loaded.CornerRadius);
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
