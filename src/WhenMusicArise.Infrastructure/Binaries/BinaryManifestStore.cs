using System.Text.Json;
using System.Text.Json.Serialization;

namespace WhenMusicArise.Infrastructure.Binaries;

/// <summary>
/// Estado persistido del auto-actualizador: versión instalada, fecha de la
/// última consulta y ETag de GitHub para aprovechar las respuestas 304.
/// </summary>
public sealed class BinaryManifest
{
    public string? YtDlpVersion { get; set; }

    public DateTimeOffset? YtDlpInstalledAtUtc { get; set; }

    public DateTimeOffset? LastCheckedAtUtc { get; set; }

    public string? LatestReleaseTag { get; set; }

    public string? ETag { get; set; }
}

/// <summary>
/// Persistencia atómica de <c>manifest.json</c> en la carpeta de binarios.
/// </summary>
public sealed class BinaryManifestStore
{
    public const string FileName = "manifest.json";

    private const string TemporaryFileName = FileName + ".tmp";

    private static readonly JsonSerializerOptions SerializerOptions = CreateSerializerOptions();

    private readonly string _filePath;

    public BinaryManifestStore(string binariesDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(binariesDirectory);

        var directory = Path.GetFullPath(binariesDirectory.Trim());
        _filePath = Path.Combine(directory, FileName);
    }

    public string FilePath => _filePath;

    public async Task<BinaryManifest> LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                return new BinaryManifest();
            }

            await using var stream = new FileStream(
                _filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 4096,
                useAsync: true);

            var manifest = await JsonSerializer.DeserializeAsync<BinaryManifest>(
                stream,
                SerializerOptions,
                cancellationToken);

            return manifest ?? new BinaryManifest();
        }
        catch (Exception ex) when (
            ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            // Un manifiesto corrupto se descarta; la siguiente consulta lo regenera.
            return new BinaryManifest();
        }
    }

    public async Task SaveAsync(
        BinaryManifest manifest,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        var directory = Path.GetDirectoryName(_filePath)
            ?? throw new InvalidOperationException("No se pudo determinar la carpeta de binarios.");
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
                    manifest,
                    SerializerOptions,
                    cancellationToken);

                await stream.FlushAsync(cancellationToken);
            }

            File.Move(temporaryFilePath, _filePath, overwrite: true);
        }
        finally
        {
            TryDeleteTemporaryFile(temporaryFilePath);
        }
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
