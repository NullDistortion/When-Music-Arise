using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Runtime.InteropServices;
using System.Text.Json;
using WhenMusicArise.Application.Processes;
using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Infrastructure.Binaries;

/// <summary>
/// Auto-actualizador de <c>yt-dlp</c>: consulta GitHub con ETag, descarga el
/// asset de la plataforma, exige el hash publicado en <c>SHA2-256SUMS</c> y solo
/// entonces reemplaza el ejecutable. También diagnostica <c>ffmpeg</c> y
/// <c>deno</c> y ofrece su página oficial de descarga.
/// </summary>
public sealed class BinaryManager : IBinaryManager, IDisposable
{
    public static readonly TimeSpan DefaultCheckInterval = TimeSpan.FromHours(12);

    private const string DownloadTemporaryFileName = "yt-dlp.download.tmp";
    private const int DownloadBufferSize = 81920;
    private static readonly TimeSpan VersionProbeTimeout = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan ManualCheckTimeout = TimeSpan.FromSeconds(30);

    private readonly HttpClient _httpClient;
    private readonly IExternalProcessRunner _processRunner;
    private readonly BinaryPathResolver _pathResolver;
    private readonly BinaryManifestStore _manifestStore;
    private readonly BinaryIntegrityVerifier _integrityVerifier;
    private readonly GitHubReleaseClient _releaseClient;
    private readonly TimeSpan _checkInterval;
    private readonly Func<DateTimeOffset> _clock;
    private readonly SemaphoreSlim _operationGate = new(1, 1);

    public BinaryManager(
        HttpClient httpClient,
        IExternalProcessRunner processRunner,
        BinaryPathResolver pathResolver,
        BinaryManifestStore manifestStore,
        BinaryIntegrityVerifier? integrityVerifier = null,
        TimeSpan? checkInterval = null,
        Func<DateTimeOffset>? clock = null)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _processRunner = processRunner ?? throw new ArgumentNullException(nameof(processRunner));
        _pathResolver = pathResolver ?? throw new ArgumentNullException(nameof(pathResolver));
        _manifestStore = manifestStore ?? throw new ArgumentNullException(nameof(manifestStore));
        _integrityVerifier = integrityVerifier ?? new BinaryIntegrityVerifier();
        _releaseClient = new GitHubReleaseClient(_httpClient);
        _checkInterval = checkInterval ?? DefaultCheckInterval;
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
    }

    public string BinariesDirectory => _pathResolver.BinariesDirectory;

    public string GetExecutablePath(BinaryKind kind) =>
        _pathResolver.ResolveExecutionPath(kind);

    public Uri GetOfficialDownloadPage(BinaryKind kind) => kind switch
    {
        BinaryKind.YtDlp => new Uri("https://github.com/yt-dlp/yt-dlp/releases/latest"),
        BinaryKind.Ffmpeg => new Uri("https://ffmpeg.org/download.html"),
        BinaryKind.Deno => new Uri("https://deno.com/"),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Binario desconocido.")
    };

    public async Task<IReadOnlyList<BinaryStatus>> GetStatusesAsync(
        CancellationToken cancellationToken = default)
    {
        var manifest = await _manifestStore
            .LoadAsync(cancellationToken)
            .ConfigureAwait(false);

        var tasks = new[]
        {
            CreateStatusAsync(BinaryKind.YtDlp, manifest, cancellationToken),
            CreateStatusAsync(BinaryKind.Ffmpeg, manifest, cancellationToken),
            CreateStatusAsync(BinaryKind.Deno, manifest, cancellationToken)
        };

        return await Task.WhenAll(tasks).ConfigureAwait(false);
    }

    public async Task<BinaryUpdateCheckResult> CheckForUpdatesAsync(
        bool force = false,
        CancellationToken cancellationToken = default)
    {
        await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var manifest = await _manifestStore
                .LoadAsync(cancellationToken)
                .ConfigureAwait(false);

            var now = _clock();
            var installedPath = _pathResolver.FindInstalledPath(BinaryKind.YtDlp);
            var isInstalled = installedPath is not null;
            var installedVersion = await GetInstalledVersionAsync(
                    BinaryKind.YtDlp,
                    installedPath,
                    manifest,
                    cancellationToken)
                .ConfigureAwait(false);

            if (!force &&
                manifest.LastCheckedAtUtc is { } lastChecked &&
                now - lastChecked < _checkInterval)
            {
                return CreateCheckResult(
                    manifest.LatestReleaseTag,
                    isInstalled,
                    installedVersion,
                    now,
                    wasSkipped: true,
                    notModified: false,
                    errorMessage: null);
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(ManualCheckTimeout);

            try
            {
                var response = await _releaseClient
                    .GetLatestReleaseAsync(manifest.ETag, timeout.Token)
                    .ConfigureAwait(false);

                manifest.LastCheckedAtUtc = now;

                if (response.NotModified)
                {
                    if (!string.IsNullOrWhiteSpace(response.ETag))
                    {
                        manifest.ETag = response.ETag;
                    }

                    await _manifestStore
                        .SaveAsync(manifest, cancellationToken)
                        .ConfigureAwait(false);

                    return CreateCheckResult(
                        manifest.LatestReleaseTag,
                        isInstalled,
                        installedVersion,
                        now,
                        wasSkipped: false,
                        notModified: true,
                        errorMessage: null);
                }

                var release = response.Release
                    ?? throw new InvalidOperationException(
                        "GitHub no devolvió información del release.");

                manifest.LatestReleaseTag = release.TagName;
                manifest.ETag = string.IsNullOrWhiteSpace(response.ETag)
                    ? manifest.ETag
                    : response.ETag;

                await _manifestStore
                    .SaveAsync(manifest, cancellationToken)
                    .ConfigureAwait(false);

                return CreateCheckResult(
                    release.TagName,
                    isInstalled,
                    installedVersion,
                    now,
                    wasSkipped: false,
                    notModified: false,
                    errorMessage: null);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return CreateCheckResult(
                    manifest.LatestReleaseTag,
                    isInstalled,
                    installedVersion,
                    now,
                    wasSkipped: false,
                    notModified: false,
                    errorMessage: "La consulta a GitHub tardó demasiado. Inténtalo de nuevo.");
            }
            catch (Exception ex) when (
                ex is HttpRequestException or IOException or JsonException or
                InvalidOperationException or NotSupportedException)
            {
                return CreateCheckResult(
                    manifest.LatestReleaseTag,
                    isInstalled,
                    installedVersion,
                    now,
                    wasSkipped: false,
                    notModified: false,
                    errorMessage: $"No se pudo consultar GitHub: {ex.Message}");
            }
        }
        finally
        {
            _operationGate.Release();
        }
    }

    public async Task<BinaryUpdateResult> UpdateAsync(
        BinaryKind kind,
        IProgress<BinaryUpdateProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (kind != BinaryKind.YtDlp)
        {
            return BinaryUpdateResult.Failure(
                "La instalación asistida de este binario se realiza desde su página oficial.");
        }

        await _operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        var temporaryFilePath = Path.Combine(BinariesDirectory, DownloadTemporaryFileName);
        try
        {
            Report(progress, 2, "Consultando la última versión del motor en GitHub…");

            var response = await _releaseClient
                .GetLatestReleaseAsync(etag: null, cancellationToken)
                .ConfigureAwait(false);

            if (response.NotModified || response.Release is null)
            {
                return BinaryUpdateResult.Failure(
                    "GitHub no devolvió un release descargable del motor.");
            }

            var release = response.Release;
            var assetName = GitHubReleaseParser.SelectYtDlpAssetName(
                GetCurrentPlatform(),
                RuntimeInformation.OSArchitecture);

            if (string.IsNullOrWhiteSpace(assetName))
            {
                return BinaryUpdateResult.Failure(
                    "El auto-actualizador no tiene un binario de yt-dlp para este sistema " +
                    "operativo y arquitectura.");
            }

            var asset = GitHubReleaseParser.FindAsset(release, assetName);
            if (asset is null)
            {
                return BinaryUpdateResult.Failure(
                    $"El release {release.TagName} no contiene el binario esperado ({assetName}).");
            }

            var checksumsAsset = GitHubReleaseParser.FindAsset(
                release,
                GitHubReleaseParser.ChecksumsAssetName);

            if (checksumsAsset is null)
            {
                // Sin checksums publicados no se actualiza: la integridad es obligatoria.
                return BinaryUpdateResult.Failure(
                    $"El release {release.TagName} no publica {GitHubReleaseParser.ChecksumsAssetName}. " +
                    "Por seguridad, no se reemplazó el motor actual.");
            }

            Report(progress, 8, "Descargando el archivo de sumas de verificación…");
            var checksumsContent = await _httpClient
                .GetStringAsync(CreateAssetUri(checksumsAsset), cancellationToken)
                .ConfigureAwait(false);

            var expectedSha256 = BinaryIntegrityVerifier.FindExpectedHash(
                checksumsContent,
                asset.Name);

            if (string.IsNullOrWhiteSpace(expectedSha256))
            {
                return BinaryUpdateResult.Failure(
                    $"No se encontró el hash SHA-256 de {asset.Name} en el release. " +
                    "Por seguridad, no se reemplazó el motor actual.");
            }

            Directory.CreateDirectory(BinariesDirectory);
            TryDeleteFile(temporaryFilePath);

            Report(progress, 12, $"Descargando {asset.Name}…");
            await DownloadAsync(asset, temporaryFilePath, progress, cancellationToken)
                .ConfigureAwait(false);

            Report(progress, 92, "Verificando la integridad SHA-256…");
            var verification = await _integrityVerifier
                .VerifyAndPromoteAsync(
                    temporaryFilePath,
                    _pathResolver.GetManagedPath(BinaryKind.YtDlp),
                    expectedSha256,
                    cancellationToken)
                .ConfigureAwait(false);

            if (!verification.Succeeded)
            {
                return BinaryUpdateResult.Failure(
                    verification.ErrorMessage ?? "La verificación del binario falló.");
            }

            var manifest = await _manifestStore
                .LoadAsync(cancellationToken)
                .ConfigureAwait(false);

            var now = _clock();
            manifest.YtDlpVersion = release.TagName;
            manifest.YtDlpInstalledAtUtc = now;
            manifest.LastCheckedAtUtc = now;
            manifest.LatestReleaseTag = release.TagName;
            manifest.ETag = string.IsNullOrWhiteSpace(response.ETag)
                ? manifest.ETag
                : response.ETag;

            await _manifestStore
                .SaveAsync(manifest, cancellationToken)
                .ConfigureAwait(false);

            Report(progress, 100, $"Motor actualizado a la versión {release.TagName}.");
            return BinaryUpdateResult.Success(release.TagName);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            TryDeleteFile(temporaryFilePath);
            return BinaryUpdateResult.Canceled();
        }
        catch (OperationCanceledException)
        {
            TryDeleteFile(temporaryFilePath);
            return BinaryUpdateResult.Failure(
                "La descarga del motor tardó demasiado o la conexión se interrumpió.");
        }
        catch (Exception ex) when (
            ex is HttpRequestException or IOException or UnauthorizedAccessException or
            JsonException or InvalidOperationException or NotSupportedException or ArgumentException)
        {
            TryDeleteFile(temporaryFilePath);
            return BinaryUpdateResult.Failure(
                $"No se pudo actualizar el motor: {ex.Message}");
        }
        finally
        {
            _operationGate.Release();
        }
    }

    public void Dispose()
    {
        _httpClient.Dispose();
        _operationGate.Dispose();
    }

    private async Task<BinaryStatus> CreateStatusAsync(
        BinaryKind kind,
        BinaryManifest manifest,
        CancellationToken cancellationToken)
    {
        var installedPath = _pathResolver.FindInstalledPath(kind);
        var version = await GetInstalledVersionAsync(
                kind,
                installedPath,
                manifest,
                cancellationToken)
            .ConfigureAwait(false);

        return new BinaryStatus(
            kind,
            GetDisplayName(kind),
            installedPath is not null,
            version,
            installedPath);
    }

    private async Task<string?> GetInstalledVersionAsync(
        BinaryKind kind,
        string? installedPath,
        BinaryManifest manifest,
        CancellationToken cancellationToken)
    {
        if (installedPath is null)
        {
            return null;
        }

        if (kind == BinaryKind.YtDlp &&
            _pathResolver.IsManaged(kind) &&
            !string.IsNullOrWhiteSpace(manifest.YtDlpVersion))
        {
            return manifest.YtDlpVersion;
        }

        return await TryGetVersionAsync(kind, installedPath, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<string?> TryGetVersionAsync(
        BinaryKind kind,
        string executablePath,
        CancellationToken cancellationToken)
    {
        var arguments = kind switch
        {
            BinaryKind.YtDlp => new[] { "--version" },
            BinaryKind.Ffmpeg => new[] { "-version" },
            BinaryKind.Deno => new[] { "--version" },
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Binario desconocido.")
        };

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(VersionProbeTimeout);

        try
        {
            var result = await _processRunner
                .RunAsync(
                    new ExternalProcessRequest(executablePath, arguments),
                    onStandardOutputLine: null,
                    timeout.Token)
                .ConfigureAwait(false);

            if (result.WasCanceled || result.ExitCode != 0)
            {
                return null;
            }

            return ParseVersion(kind, result.StandardOutput, result.StandardError);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception ex) when (
            ex is Win32Exception or InvalidOperationException or IOException or
            UnauthorizedAccessException or NotSupportedException)
        {
            return null;
        }
    }

    private async Task DownloadAsync(
        GitHubReleaseAsset asset,
        string temporaryFilePath,
        IProgress<BinaryUpdateProgress>? progress,
        CancellationToken cancellationToken)
    {
        var uri = CreateAssetUri(asset);

        using var response = await _httpClient
            .GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"La descarga del motor respondió {(int)response.StatusCode} {response.ReasonPhrase}.",
                inner: null,
                response.StatusCode);
        }

        var totalBytes = response.Content.Headers.ContentLength;
        var stopwatch = Stopwatch.StartNew();
        var lastReportedPercentage = 12d;
        long downloadedBytes = 0;

        await using var source = await response.Content
            .ReadAsStreamAsync(cancellationToken)
            .ConfigureAwait(false);

        await using var destination = new FileStream(
            temporaryFilePath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            DownloadBufferSize,
            useAsync: true);

        var buffer = new byte[DownloadBufferSize];
        int read;
        while ((read = await source
                   .ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken)
                   .ConfigureAwait(false)) > 0)
        {
            await destination
                .WriteAsync(buffer.AsMemory(0, read), cancellationToken)
                .ConfigureAwait(false);

            downloadedBytes += read;

            if (totalBytes is > 0)
            {
                var percentage = 12d + (downloadedBytes * 78d / totalBytes.Value);
                if (percentage - lastReportedPercentage >= 2 ||
                    stopwatch.Elapsed >= TimeSpan.FromSeconds(1))
                {
                    lastReportedPercentage = percentage;
                    stopwatch.Restart();
                    Report(
                        progress,
                        percentage,
                        $"Descargando el motor… {FormatMegabytes(downloadedBytes)} de " +
                        $"{FormatMegabytes(totalBytes.Value)}");
                }
            }
            else if (stopwatch.Elapsed >= TimeSpan.FromSeconds(1))
            {
                stopwatch.Restart();
                Report(
                    progress,
                    lastReportedPercentage,
                    $"Descargando el motor… {FormatMegabytes(downloadedBytes)}");
            }
        }

        await destination.FlushAsync(cancellationToken).ConfigureAwait(false);
        Report(progress, 90, "Descarga completada. Preparando la verificación…");
    }

    private static BinaryUpdateCheckResult CreateCheckResult(
        string? latestVersion,
        bool isInstalled,
        string? installedVersion,
        DateTimeOffset checkedAt,
        bool wasSkipped,
        bool notModified,
        string? errorMessage)
    {
        var updateAvailable = errorMessage is null &&
                              !string.IsNullOrWhiteSpace(latestVersion) &&
                              (!isInstalled ||
                               string.IsNullOrWhiteSpace(installedVersion) ||
                               IsNewer(latestVersion, installedVersion));

        return new BinaryUpdateCheckResult(
            updateAvailable,
            isInstalled,
            wasSkipped,
            notModified,
            installedVersion,
            latestVersion,
            checkedAt,
            errorMessage);
    }

    private static bool IsNewer(string latestVersion, string installedVersion)
    {
        var latest = GitHubReleaseParser.NormalizeTag(latestVersion);
        var installed = GitHubReleaseParser.NormalizeTag(installedVersion);

        if (Version.TryParse(latest, out var latestNumber) &&
            Version.TryParse(installed, out var installedNumber))
        {
            return latestNumber > installedNumber;
        }

        return !string.Equals(latest, installed, StringComparison.OrdinalIgnoreCase);
    }

    private static string? ParseVersion(
        BinaryKind kind,
        string? standardOutput,
        string? standardError)
    {
        var text = !string.IsNullOrWhiteSpace(standardOutput)
            ? standardOutput
            : standardError;

        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var firstLine = text
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault();

        if (string.IsNullOrWhiteSpace(firstLine))
        {
            return null;
        }

        if (kind == BinaryKind.YtDlp)
        {
            return firstLine;
        }

        if (kind == BinaryKind.Deno)
        {
            var tokens = firstLine.Split(
                [' ', '\t'],
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            return tokens.Length >= 2 ? tokens[1] : firstLine;
        }

        var versionMarker = firstLine.IndexOf("version ", StringComparison.OrdinalIgnoreCase);
        if (versionMarker >= 0)
        {
            var remainder = firstLine[(versionMarker + "version ".Length)..];
            var token = remainder.Split(
                [' ', '\t'],
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .FirstOrDefault();
            return string.IsNullOrWhiteSpace(token) ? firstLine : token;
        }

        return firstLine;
    }

    private static string GetDisplayName(BinaryKind kind) => kind switch
    {
        BinaryKind.YtDlp => "yt-dlp (motor de descarga)",
        BinaryKind.Ffmpeg => "ffmpeg (conversión MP3)",
        BinaryKind.Deno => "deno (runtime JavaScript)",
        _ => kind.ToString()
    };

    private static OSPlatform GetCurrentPlatform()
    {
        if (OperatingSystem.IsWindows())
        {
            return OSPlatform.Windows;
        }

        if (OperatingSystem.IsLinux())
        {
            return OSPlatform.Linux;
        }

        if (OperatingSystem.IsMacOS())
        {
            return OSPlatform.OSX;
        }

        return OSPlatform.Create("UNKNOWN");
    }

    private static Uri CreateAssetUri(GitHubReleaseAsset asset)
    {
        ArgumentNullException.ThrowIfNull(asset);

        if (!Uri.TryCreate(asset.BrowserDownloadUrl, UriKind.Absolute, out var uri) ||
            (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
             !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                $"GitHub devolvió una URL de descarga no válida para {asset.Name}.");
        }

        return uri;
    }

    private static string FormatMegabytes(long bytes) =>
        $"{bytes / 1024d / 1024d:0.0} MB";

    private static void Report(
        IProgress<BinaryUpdateProgress>? progress,
        double percentage,
        string statusMessage) =>
        progress?.Report(new BinaryUpdateProgress(percentage, statusMessage));

    private static void TryDeleteFile(string path)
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
            // La limpieza no debe ocultar el resultado de la actualización.
        }
    }
}
