using System.Text.Json;
using System.Text.Json.Serialization;
using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Infrastructure.Configuration;

/// <summary>
/// Persistencia JSON de <see cref="AppSettings"/> con escritura atómica y
/// recuperación segura ante archivos inexistentes o malformados.
/// </summary>
public sealed class JsonSettingsRepository : ISettingsRepository
{
    public const string FileName = "settings.json";

    private const string TemporaryFileName = FileName + ".tmp";

    private static readonly JsonSerializerOptions SerializerOptions = CreateSerializerOptions();

    private readonly IConfigPathResolver _configPathResolver;
    private readonly string _defaultMusicDirectory;

    public JsonSettingsRepository(IConfigPathResolver configPathResolver)
        : this(configPathResolver, GetDefaultMusicDirectory())
    {
    }

    /// <summary>
    /// Constructor para pruebas: permite definir una carpeta de música
    /// predeterminada aislada del sistema real.
    /// </summary>
    public JsonSettingsRepository(
        IConfigPathResolver configPathResolver,
        string defaultMusicDirectory)
    {
        _configPathResolver = configPathResolver
            ?? throw new ArgumentNullException(nameof(configPathResolver));

        ArgumentException.ThrowIfNullOrWhiteSpace(defaultMusicDirectory);
        _defaultMusicDirectory = defaultMusicDirectory;
    }

    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        var filePath = await GetSettingsFilePathAsync(cancellationToken);

        try
        {
            if (!File.Exists(filePath))
            {
                return CreateDefaultSettings();
            }

            await using var stream = new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 4096,
                useAsync: true);

            var settings = await JsonSerializer.DeserializeAsync<AppSettings>(
                stream,
                SerializerOptions,
                cancellationToken);

            return Normalize(settings ?? CreateDefaultSettings());
        }
        catch (Exception ex) when (
            ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            // Un JSON corrupto no debe bloquear el arranque.
            return CreateDefaultSettings();
        }
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var filePath = await GetSettingsFilePathAsync(cancellationToken);
        var directory = Path.GetDirectoryName(filePath)
            ?? throw new InvalidOperationException("No se pudo determinar la carpeta de configuración.");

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
                    Normalize(settings.Clone()),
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

    public async Task ResetAllAsync(CancellationToken cancellationToken = default)
    {
        var filePath = await GetSettingsFilePathAsync(cancellationToken);
        var directory = Path.GetDirectoryName(filePath)
            ?? throw new InvalidOperationException("No se pudo determinar la carpeta de configuración.");

        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }

        var temporaryFilePath = Path.Combine(directory, TemporaryFileName);
        if (File.Exists(temporaryFilePath))
        {
            File.Delete(temporaryFilePath);
        }
    }

    public async Task<bool> SettingsFileExistsAsync(CancellationToken cancellationToken = default)
    {
        var filePath = await GetSettingsFilePathAsync(cancellationToken);
        return File.Exists(filePath);
    }

    private async Task<string> GetSettingsFilePathAsync(CancellationToken cancellationToken)
    {
        var directory = await _configPathResolver.ResolveActiveDirectoryAsync(cancellationToken);
        return Path.Combine(directory, FileName);
    }

    private AppSettings CreateDefaultSettings() => new()
    {
        DownloadDirectory = _defaultMusicDirectory,
        PreferredAuthMode = PreferredAuthMode.Anonymous,
        ShowWelcomeGreeting = true
    };

    private AppSettings Normalize(AppSettings settings)
    {
        settings.DownloadDirectory = string.IsNullOrWhiteSpace(settings.DownloadDirectory)
            ? _defaultMusicDirectory
            : settings.DownloadDirectory.Trim();

        settings.TaggerExecutablePath = settings.TaggerExecutablePath?.Trim() ?? string.Empty;
        settings.SelectedTaggerId = settings.SelectedTaggerId?.Trim() ?? string.Empty;
        settings.UserDisplayName = NormalizeOptional(settings.UserDisplayName);
        settings.BrowserForCookies = NormalizeOptional(settings.BrowserForCookies);
        settings.CookiesFilePath = NormalizeOptional(settings.CookiesFilePath);

        if (!Enum.IsDefined(settings.PreferredAuthMode))
        {
            settings.PreferredAuthMode = PreferredAuthMode.Anonymous;
        }

        if (!Enum.IsDefined(settings.NamingFormat))
        {
            settings.NamingFormat = FileNamingFormat.ArtistAndTrack;
        }

        if (!Enum.IsDefined(settings.PreferredQualityTier))
        {
            settings.PreferredQualityTier = AudioQualityTier.Maximum;
        }

        if (!Enum.IsDefined(settings.PreferredOutputFormat))
        {
            settings.PreferredOutputFormat = AudioOutputFormat.Mp3;
        }

        return settings;
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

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
            // La escritura atómica ya terminó o falló; el temporal se limpiará
            // en el siguiente guardado.
        }
    }

    private static string GetDefaultMusicDirectory()
    {
        var musicDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
        if (!string.IsNullOrWhiteSpace(musicDirectory))
        {
            return musicDirectory;
        }

        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return string.IsNullOrWhiteSpace(profile)
            ? Environment.CurrentDirectory
            : Path.Combine(profile, "Music");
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
