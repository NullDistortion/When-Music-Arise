using System.Net;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using WhenMusicArise.Application.Processes;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;
using WhenMusicArise.Infrastructure.Binaries;

namespace WhenMusicArise.Infrastructure.Tests.Binaries;

public sealed class BinaryManagerTests : IDisposable
{
    private static readonly DateTimeOffset FixedNow =
        new(2026, 1, 15, 10, 30, 0, TimeSpan.Zero);

    private readonly string _temporaryDirectory = Path.Combine(
        Path.GetTempPath(),
        "when-music-arise-tests",
        Guid.NewGuid().ToString("N"));

    private readonly string _binDirectory;

    public BinaryManagerTests()
    {
        _binDirectory = Path.Combine(_temporaryDirectory, "bin");
    }

    [Fact]
    public async Task UpdateAsync_downloads_verifies_and_promotes_ytdlp()
    {
        var binaryBytes = Encoding.UTF8.GetBytes("verified yt-dlp binary");
        var expectedHash = Convert.ToHexStringLower(SHA256.HashData(binaryBytes));
        var assetName = GetCurrentYtDlpAssetName();
        var handler = CreateReleaseHandler(
            assetName,
            expectedHash,
            binaryBytes,
            etag: "\"etag-update\"");

        using var manager = CreateManager(handler);
        var progress = new CollectingProgress();

        var result = await manager.UpdateAsync(BinaryKind.YtDlp, progress);

        Assert.True(result.Succeeded, result.Message);
        Assert.Equal("2025.12.12", result.Version);

        var destination = Path.Combine(
            _binDirectory,
            BinaryPathResolver.GetExecutableFileName(BinaryKind.YtDlp));
        Assert.True(File.Exists(destination));
        Assert.Equal(binaryBytes, await File.ReadAllBytesAsync(destination));
        Assert.False(File.Exists(Path.Combine(_binDirectory, "yt-dlp.download.tmp")));

        var manifest = await new BinaryManifestStore(_binDirectory).LoadAsync();
        Assert.Equal("2025.12.12", manifest.YtDlpVersion);
        Assert.Equal("2025.12.12", manifest.LatestReleaseTag);
        Assert.Equal("\"etag-update\"", manifest.ETag);
        Assert.Equal(FixedNow, manifest.YtDlpInstalledAtUtc);

        Assert.Contains(
            progress.Values,
            value => value.StatusMessage.Contains("SHA-256", StringComparison.Ordinal));
        Assert.Contains(progress.Values, value => Math.Abs(value.Percentage - 100) < 0.01);
    }

    [Fact]
    public async Task UpdateAsync_rejects_a_hash_mismatch_and_preserves_the_current_binary()
    {
        var assetName = GetCurrentYtDlpAssetName();
        var handler = CreateReleaseHandler(
            assetName,
            expectedHash: new string('0', 64),
            Encoding.UTF8.GetBytes("tampered binary"),
            etag: null);

        Directory.CreateDirectory(_binDirectory);
        var destination = Path.Combine(
            _binDirectory,
            BinaryPathResolver.GetExecutableFileName(BinaryKind.YtDlp));
        await File.WriteAllTextAsync(destination, "current binary");

        using var manager = CreateManager(handler);

        var result = await manager.UpdateAsync(BinaryKind.YtDlp);

        Assert.False(result.Succeeded);
        Assert.Contains("SHA-256", result.Message, StringComparison.Ordinal);
        Assert.Equal("current binary", await File.ReadAllTextAsync(destination));
        Assert.False(File.Exists(Path.Combine(_binDirectory, "yt-dlp.download.tmp")));
    }

    [Fact]
    public async Task UpdateAsync_fails_without_promoting_when_the_release_has_no_checksums()
    {
        var assetName = GetCurrentYtDlpAssetName();
        var handler = new StubHttpMessageHandler(request =>
        {
            if (request.RequestUri == GitHubReleaseClient.LatestYtDlpReleaseUri)
            {
                return CreateJsonResponse(CreateReleaseJson(assetName, includeChecksums: false));
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(Encoding.UTF8.GetBytes("binary"))
            };
        });

        using var manager = CreateManager(handler);

        var result = await manager.UpdateAsync(BinaryKind.YtDlp);

        Assert.False(result.Succeeded);
        Assert.Contains("SHA2-256SUMS", result.Message, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(
            _binDirectory,
            BinaryPathResolver.GetExecutableFileName(BinaryKind.YtDlp))));
    }

    [Fact]
    public async Task CheckForUpdatesAsync_skips_the_network_within_the_configured_interval()
    {
        Directory.CreateDirectory(_binDirectory);
        var destination = Path.Combine(
            _binDirectory,
            BinaryPathResolver.GetExecutableFileName(BinaryKind.YtDlp));
        await File.WriteAllTextAsync(destination, "installed binary");

        var store = new BinaryManifestStore(_binDirectory);
        await store.SaveAsync(new BinaryManifest
        {
            YtDlpVersion = "2024.01.01",
            LatestReleaseTag = "2025.01.01",
            LastCheckedAtUtc = FixedNow.AddHours(-1)
        });

        var handler = new StubHttpMessageHandler(
            _ => throw new InvalidOperationException("No debía consultarse GitHub."));

        using var manager = CreateManager(handler);

        var check = await manager.CheckForUpdatesAsync(force: false);

        Assert.True(check.WasSkipped);
        Assert.False(check.NotModified);
        Assert.True(check.IsUpdateAvailable);
        Assert.True(check.IsInstalled);
        Assert.Equal("2024.01.01", check.InstalledVersion);
        Assert.Equal("2025.01.01", check.LatestVersion);
        Assert.Equal(0, handler.RequestCount);
    }

    [Fact]
    public async Task CheckForUpdatesAsync_persists_the_etag_and_reuses_the_cache()
    {
        var handler = new StubHttpMessageHandler(request =>
        {
            Assert.Equal(
                GitHubReleaseClient.LatestYtDlpReleaseUri,
                request.RequestUri);

            var response = CreateJsonResponse(
                CreateReleaseJson("yt-dlp.exe", includeChecksums: true));
            response.Headers.ETag = new EntityTagHeaderValue("\"etag-1\"");
            return response;
        });

        using var manager = CreateManager(handler);

        var check = await manager.CheckForUpdatesAsync(force: false);

        Assert.False(check.WasSkipped);
        Assert.False(check.NotModified);
        Assert.True(check.IsUpdateAvailable);
        Assert.False(check.IsInstalled);
        Assert.Equal("2025.12.12", check.LatestVersion);

        var manifest = await new BinaryManifestStore(_binDirectory).LoadAsync();
        Assert.Equal("\"etag-1\"", manifest.ETag);
        Assert.Equal("2025.12.12", manifest.LatestReleaseTag);
        Assert.Equal(FixedNow, manifest.LastCheckedAtUtc);

        var secondCheck = await manager.CheckForUpdatesAsync(force: false);

        Assert.True(secondCheck.WasSkipped);
        Assert.Equal(1, handler.RequestCount);
    }

    [Fact]
    public async Task CheckForUpdatesAsync_handles_not_modified_and_refreshes_the_check_date()
    {
        var store = new BinaryManifestStore(_binDirectory);
        await store.SaveAsync(new BinaryManifest
        {
            LatestReleaseTag = "2025.12.12",
            ETag = "\"etag-old\"",
            LastCheckedAtUtc = FixedNow.AddDays(-2)
        });

        var handler = new StubHttpMessageHandler(request =>
        {
            Assert.True(
                request.Headers.TryGetValues("If-None-Match", out var values),
                "No se envió If-None-Match.");
            Assert.Contains("\"etag-old\"", values);

            var response = new HttpResponseMessage(HttpStatusCode.NotModified);
            response.Headers.ETag = new EntityTagHeaderValue("\"etag-old\"");
            return response;
        });

        using var manager = CreateManager(handler);

        var check = await manager.CheckForUpdatesAsync(force: true);

        Assert.True(check.NotModified);
        Assert.False(check.WasSkipped);
        Assert.Equal("2025.12.12", check.LatestVersion);

        var manifest = await store.LoadAsync();
        Assert.Equal(FixedNow, manifest.LastCheckedAtUtc);
    }

    [Fact]
    public async Task GetStatusesAsync_reports_all_three_binaries_as_missing_when_absent()
    {
        var handler = new StubHttpMessageHandler(
            _ => throw new InvalidOperationException("No debía consultarse GitHub."));
        using var manager = CreateManager(handler);

        var statuses = await manager.GetStatusesAsync();

        Assert.Equal(3, statuses.Count);
        Assert.All(statuses, status => Assert.False(status.IsInstalled));
        Assert.All(statuses, status => Assert.Equal("Faltante", status.StateLabel));
        Assert.Contains(statuses, status => status.Kind == BinaryKind.YtDlp);
        Assert.Contains(statuses, status => status.Kind == BinaryKind.Ffmpeg);
        Assert.Contains(statuses, status => status.Kind == BinaryKind.Deno);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_temporaryDirectory))
            {
                Directory.Delete(_temporaryDirectory, recursive: true);
            }
        }
        catch (IOException)
        {
            // La limpieza no debe ocultar el resultado de la prueba.
        }
    }

    private BinaryManager CreateManager(StubHttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler);
        var pathResolver = new BinaryPathResolver(_binDirectory, _ => null);

        return new BinaryManager(
            httpClient,
            new ThrowingProcessRunner(),
            pathResolver,
            new BinaryManifestStore(_binDirectory),
            new BinaryIntegrityVerifier(),
            BinaryManager.DefaultCheckInterval,
            () => FixedNow);
    }

    private static StubHttpMessageHandler CreateReleaseHandler(
        string assetName,
        string expectedHash,
        byte[] binaryBytes,
        string? etag)
    {
        return new StubHttpMessageHandler(request =>
        {
            if (request.RequestUri == GitHubReleaseClient.LatestYtDlpReleaseUri)
            {
                var response = CreateJsonResponse(
                    CreateReleaseJson(assetName, includeChecksums: true));
                if (!string.IsNullOrWhiteSpace(etag))
                {
                    response.Headers.ETag = new EntityTagHeaderValue(etag);
                }

                return response;
            }

            if (request.RequestUri?.AbsolutePath.EndsWith(
                    "/sums",
                    StringComparison.Ordinal) == true)
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        $"{expectedHash}  {assetName}\n",
                        Encoding.UTF8,
                        "text/plain")
                };
            }

            if (request.RequestUri?.AbsolutePath.EndsWith(
                    "/binary",
                    StringComparison.Ordinal) == true)
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new ByteArrayContent(binaryBytes)
                };
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });
    }

    private static string CreateReleaseJson(string assetName, bool includeChecksums)
    {
        var assets = new List<object>
        {
            new
            {
                name = assetName,
                browser_download_url = "https://example.test/binary"
            }
        };

        if (includeChecksums)
        {
            assets.Add(new
            {
                name = "SHA2-256SUMS",
                browser_download_url = "https://example.test/sums"
            });
        }

        return JsonSerializer.Serialize(new
        {
            tag_name = "2025.12.12",
            assets
        });
    }

    private static HttpResponseMessage CreateJsonResponse(string json) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    private static string GetCurrentYtDlpAssetName()
    {
        var platform = OperatingSystem.IsWindows()
            ? OSPlatform.Windows
            : OperatingSystem.IsLinux()
                ? OSPlatform.Linux
                : OSPlatform.OSX;

        return GitHubReleaseParser.SelectYtDlpAssetName(
                   platform,
                   RuntimeInformation.OSArchitecture)
               ?? throw new InvalidOperationException(
                   "La plataforma de pruebas no tiene asset de yt-dlp.");
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _handler;

        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> handler)
        {
            _handler = handler;
        }

        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestCount++;
            return Task.FromResult(_handler(request));
        }
    }

    private sealed class ThrowingProcessRunner : IExternalProcessRunner
    {
        public Task<ExternalProcessResult> RunAsync(
            ExternalProcessRequest request,
            Action<string>? onStandardOutputLine = null,
            CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException(
                "No debía ejecutarse ningún proceso durante esta prueba.");
    }

    private sealed class CollectingProgress : IProgress<BinaryUpdateProgress>
    {
        public List<BinaryUpdateProgress> Values { get; } = [];

        public void Report(BinaryUpdateProgress value) => Values.Add(value);
    }
}
