using System.Text.Json;
using System.Text.Json.Serialization;
using WhenMusicArise.Application.Theming;
using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;

namespace WhenMusicArise.Infrastructure.Configuration;

/// <summary>
/// Persistencia atómica de <c>theme.json</c> en la carpeta de configuración
/// activa. Un archivo ausente o corrupto devuelve el preset predeterminado.
/// </summary>
public sealed class JsonThemeRepository : IThemeRepository
{
    public const string FileName = "theme.json";

    private const string TemporaryFileName = FileName + ".tmp";

    private static readonly JsonSerializerOptions SerializerOptions = CreateSerializerOptions();

    private readonly IConfigPathResolver _configPathResolver;

    public JsonThemeRepository(IConfigPathResolver configPathResolver)
    {
        _configPathResolver = configPathResolver
            ?? throw new ArgumentNullException(nameof(configPathResolver));
    }

    public async Task<ThemeDefinition> LoadAsync(CancellationToken cancellationToken = default)
    {
        var filePath = await GetThemeFilePathAsync(cancellationToken);

        try
        {
            if (!File.Exists(filePath))
            {
                return ThemePresetCatalog.CreateDefault();
            }

            await using var stream = new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 4096,
                useAsync: true);

            var theme = await JsonSerializer.DeserializeAsync<ThemeDefinition>(
                stream,
                SerializerOptions,
                cancellationToken);

            return ThemeNormalizer.Normalize(theme);
        }
        catch (Exception ex) when (
            ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return ThemePresetCatalog.CreateDefault();
        }
    }

    public async Task SaveAsync(
        ThemeDefinition theme,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(theme);

        var filePath = await GetThemeFilePathAsync(cancellationToken);
        var directory = Path.GetDirectoryName(filePath)
            ?? throw new InvalidOperationException(
                "No se pudo determinar la carpeta de configuración del tema.");

        Directory.CreateDirectory(directory);
        var temporaryFilePath = Path.Combine(directory, TemporaryFileName);

        try
        {
            await using (var stream = new FileStream(
                temporaryFilePath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 4096,
                useAsync: true))
            {
                await JsonSerializer.SerializeAsync(
                    stream,
                    ThemeNormalizer.Normalize(theme),
                    SerializerOptions,
                    cancellationToken);

                await stream.FlushAsync(cancellationToken);
            }

            File.Move(temporaryFilePath, filePath, overwrite: true);
        }
        finally
        {
            TryDeleteTemporaryFile(temporaryFilePath);
        }
    }

    private async Task<string> GetThemeFilePathAsync(CancellationToken cancellationToken)
    {
        var directory = await _configPathResolver.ResolveActiveDirectoryAsync(cancellationToken);
        return Path.Combine(directory, FileName);
    }

    private static void TryDeleteTemporaryFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // El temporal se limpiará en el siguiente guardado.
        }
    }

    private static JsonSerializerOptions CreateSerializerOptions()
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        return options;
    }
}
