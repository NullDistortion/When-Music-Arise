using System.ComponentModel;
using WhenMusicArise.Application.Processes;
using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;
using WhenMusicArise.Infrastructure.Authentication;
using WhenMusicArise.Infrastructure.Downloads;
using WhenMusicArise.Infrastructure.Sources;
using WhenMusicArise.Infrastructure.Sources.Spotify;

namespace WhenMusicArise.Infrastructure.Tests.Downloads;

public sealed class YtDlpEngineTests : IDisposable
{
    private readonly string _rootDirectory;
    private readonly string _outputDirectory;

    public YtDlpEngineTests()
    {
        _rootDirectory = Path.Combine(
            Path.GetTempPath(),
            "when-music-arise-tests",
            Guid.NewGuid().ToString("N"));

        _outputDirectory = Path.Combine(_rootDirectory, "Music");
        Directory.CreateDirectory(_outputDirectory);
    }

    [Fact]
    public async Task DownloadAsync_success_promotes_file_and_reports_progress()
    {
        var progress = new CollectingProgress();
        var runner = new FakeProcessRunner((request, onLine) =>
        {
            onLine?.Invoke("[download]  50.0% of 1.00MiB at 1.00MiB/s ETA 00:01");
            onLine?.Invoke("[ExtractAudio] Destination: track.mp3");

            var stagingDirectory = GetStagingDirectory(request);
            File.WriteAllText(
                Path.Combine(stagingDirectory, "Artist - Track.mp3"),
                "audio");

            return new ExternalProcessResult(0, string.Empty, string.Empty, false);
        });

        var result = await CreateEngine(runner).DownloadAsync(
            new DownloadRequest("https://www.youtube.com/watch?v=abc123", _outputDirectory),
            progress);

        Assert.True(result.Succeeded);
        Assert.False(result.WasCanceled);
        Assert.NotNull(result.OutputFilePath);
        Assert.True(File.Exists(result.OutputFilePath));
        Assert.Equal("Artist - Track.mp3", Path.GetFileName(result.OutputFilePath));
        Assert.Single(result.OutputFilePaths!);

        Assert.Contains(
            progress.Values,
            value => value.Stage == DownloadStage.Downloading &&
                     Math.Abs(value.Percentage - 50) < 0.01);
        Assert.Contains(
            progress.Values,
            value => value.Stage == DownloadStage.Converting);
        Assert.Contains(
            progress.Values,
            value => value.Stage == DownloadStage.Completed &&
                     string.Equals(
                         value.OutputFilePath,
                         result.OutputFilePath,
                         StringComparison.Ordinal));

        Assert.False(Directory.Exists(
            Path.Combine(_outputDirectory, StagingWorkspaceManager.StagingDirectoryName)));
    }

    [Fact]
    public async Task DownloadAsync_mp3_promotes_only_the_converted_file()
    {
        var runner = new FakeProcessRunner((request, _) =>
        {
            var stagingDirectory = GetStagingDirectory(request);
            File.WriteAllText(Path.Combine(stagingDirectory, "Artist - Track.webm"), "raw");
            File.WriteAllText(Path.Combine(stagingDirectory, "Artist - Track.mp3"), "converted");

            return new ExternalProcessResult(0, string.Empty, string.Empty, false);
        });

        var result = await CreateEngine(runner).DownloadAsync(
            new DownloadRequest(
                "https://www.youtube.com/watch?v=abc123",
                _outputDirectory,
                OutputFormat: AudioOutputFormat.Mp3));

        Assert.True(result.Succeeded);
        Assert.Single(result.OutputFilePaths!);
        Assert.Equal(".mp3", Path.GetExtension(result.OutputFilePath));
        Assert.True(File.Exists(result.OutputFilePath));
    }

    [Fact]
    public async Task DownloadAsync_collection_promotes_every_audio_file()
    {
        var progress = new CollectingProgress();
        var runner = new FakeProcessRunner((request, _) =>
        {
            var stagingDirectory = GetStagingDirectory(request);
            File.WriteAllText(Path.Combine(stagingDirectory, "01 - Artist - One.mp3"), "one");
            File.WriteAllText(Path.Combine(stagingDirectory, "02 - Artist - Two.mp3"), "two");

            return new ExternalProcessResult(0, string.Empty, string.Empty, false);
        });

        var result = await CreateEngine(runner).DownloadAsync(
            new DownloadRequest(
                "https://soundcloud.com/artist/sets/album",
                _outputDirectory),
            progress);

        Assert.True(result.Succeeded);
        Assert.Equal(2, result.OutputFilePaths!.Count);
        Assert.All(result.OutputFilePaths, path => Assert.True(File.Exists(path)));
        Assert.Contains(
            progress.Values,
            value => value.Stage == DownloadStage.Completed &&
                     value.StatusMessage.Contains("2 archivos", StringComparison.Ordinal));
    }

    [Fact]
    public async Task DownloadAsync_native_format_promotes_non_mp3_audio()
    {
        var runner = new FakeProcessRunner((request, _) =>
        {
            var stagingDirectory = GetStagingDirectory(request);
            File.WriteAllText(Path.Combine(stagingDirectory, "Artist - Track.opus"), "audio");

            return new ExternalProcessResult(0, string.Empty, string.Empty, false);
        });

        var result = await CreateEngine(runner).DownloadAsync(
            new DownloadRequest(
                "https://www.youtube.com/watch?v=abc123",
                _outputDirectory,
                OutputFormat: AudioOutputFormat.NativeBest));

        Assert.True(result.Succeeded);
        Assert.NotNull(result.OutputFilePath);
        Assert.Equal(".opus", Path.GetExtension(result.OutputFilePath));
        Assert.True(File.Exists(result.OutputFilePath));
    }

    [Fact]
    public async Task DownloadAsync_failure_keeps_output_clean_and_reports_classified_error()
    {
        var runner = new FakeProcessRunner((_, _) =>
            new ExternalProcessResult(
                1,
                string.Empty,
                "ERROR: [youtube] abc123: Sign in to confirm your age. This video may be " +
                "inappropriate for some users.",
                false));

        var result = await CreateEngine(runner).DownloadAsync(
            new DownloadRequest("https://www.youtube.com/watch?v=abc123", _outputDirectory));

        Assert.False(result.Succeeded);
        Assert.False(result.WasCanceled);
        Assert.NotNull(result.ErrorMessage);
        Assert.Contains("restricción de edad", result.ErrorMessage, StringComparison.Ordinal);
        Assert.Equal(DownloadFailureKind.AgeRestricted, result.FailureKind);
        Assert.True(result.RequiresAuthenticationSetup);
        Assert.NotNull(result.ActionHint);
        Assert.Contains("Configuración", result.ActionHint, StringComparison.Ordinal);
        Assert.DoesNotContain(result.ActionHint, result.ErrorMessage, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFiles(_outputDirectory, "*.mp3"));
        Assert.False(Directory.Exists(
            Path.Combine(_outputDirectory, StagingWorkspaceManager.StagingDirectoryName)));
    }

    [Fact]
    public async Task DownloadAsync_browser_still_running_blocks_before_process_start()
    {
        var runner = new FakeProcessRunner((_, _) =>
            throw new InvalidOperationException("El proceso no debía ejecutarse."));
        var probe = new FakeBrowserProbe(isRunning: true);

        var result = await CreateEngine(runner, probe).DownloadAsync(
            new DownloadRequest(
                "https://www.youtube.com/watch?v=abc123",
                _outputDirectory,
                AuthMode: PreferredAuthMode.BrowserCookies,
                BrowserForCookies: BrowserCatalog.ChromeKey));

        Assert.False(result.Succeeded);
        Assert.NotNull(result.ErrorMessage);
        Assert.Contains("Chrome", result.ErrorMessage, StringComparison.Ordinal);
        Assert.Contains("Firefox", result.ErrorMessage, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFiles(_outputDirectory, "*.mp3"));
    }

    [Fact]
    public async Task DownloadAsync_browser_auth_ignores_stale_cookies_file_path()
    {
        var runner = new FakeProcessRunner((request, _) =>
        {
            var stagingDirectory = GetStagingDirectory(request);
            File.WriteAllText(Path.Combine(stagingDirectory, "Artist - Track.mp3"), "audio");

            return new ExternalProcessResult(0, string.Empty, string.Empty, false);
        });

        var result = await CreateEngine(runner).DownloadAsync(
            new DownloadRequest(
                "https://www.youtube.com/watch?v=abc123",
                _outputDirectory,
                CookiesFilePath: "\0stale-cookies.txt",
                AuthMode: PreferredAuthMode.BrowserCookies,
                BrowserForCookies: BrowserCatalog.FirefoxKey));

        Assert.True(result.Succeeded);
        Assert.NotNull(result.OutputFilePath);
        Assert.True(File.Exists(result.OutputFilePath));
    }

    [Fact]
    public async Task DownloadAsync_cancellation_returns_canceled_result()
    {
        var progress = new CollectingProgress();
        var runner = new FakeProcessRunner((_, _) =>
            new ExternalProcessResult(1, string.Empty, string.Empty, WasCanceled: true));

        var result = await CreateEngine(runner).DownloadAsync(
            new DownloadRequest("https://www.youtube.com/watch?v=abc123", _outputDirectory),
            progress);

        Assert.False(result.Succeeded);
        Assert.True(result.WasCanceled);
        Assert.Contains(
            progress.Values,
            value => value.Stage == DownloadStage.Cancelled);
        Assert.False(Directory.Exists(
            Path.Combine(_outputDirectory, StagingWorkspaceManager.StagingDirectoryName)));
    }

    [Fact]
    public async Task DownloadAsync_pre_canceled_token_returns_canceled_without_running()
    {
        var runner = new FakeProcessRunner((_, _) =>
            throw new InvalidOperationException("El proceso no debía ejecutarse."));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var result = await CreateEngine(runner).DownloadAsync(
            new DownloadRequest("https://www.youtube.com/watch?v=abc123", _outputDirectory),
            cancellationToken: cancellation.Token);

        Assert.True(result.WasCanceled);
        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task DownloadAsync_missing_executable_returns_failure()
    {
        var runner = new FakeProcessRunner((_, _) =>
            throw new Win32Exception(2, "No se encontró el archivo."));

        var result = await CreateEngine(runner).DownloadAsync(
            new DownloadRequest("https://www.youtube.com/watch?v=abc123", _outputDirectory));

        Assert.False(result.Succeeded);
        Assert.False(result.WasCanceled);
        Assert.NotNull(result.ErrorMessage);
        Assert.Contains(
            "No se pudo ejecutar el motor de descarga",
            result.ErrorMessage,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task DownloadAsync_invalid_url_returns_failure_without_running()
    {
        var runner = new FakeProcessRunner((_, _) =>
            throw new InvalidOperationException("El proceso no debía ejecutarse."));

        var result = await CreateEngine(runner).DownloadAsync(
            new DownloadRequest("archivo-local.mp3", _outputDirectory));

        Assert.False(result.Succeeded);
        Assert.False(result.WasCanceled);
        Assert.NotNull(result.ErrorMessage);
        Assert.Contains("URL", result.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DownloadAsync_missing_cookies_file_returns_failure()
    {
        var runner = new FakeProcessRunner((_, _) =>
            throw new InvalidOperationException("El proceso no debía ejecutarse."));
        var missingCookies = Path.Combine(_rootDirectory, "cookies.txt");

        var result = await CreateEngine(runner).DownloadAsync(
            new DownloadRequest(
                "https://www.youtube.com/watch?v=abc123",
                _outputDirectory,
                CookiesFilePath: missingCookies,
                AuthMode: PreferredAuthMode.CookiesFile));

        Assert.False(result.Succeeded);
        Assert.NotNull(result.ErrorMessage);
        Assert.Contains("cookies", result.ErrorMessage, StringComparison.OrdinalIgnoreCase);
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

    private static YtDlpEngine CreateEngine(
        IExternalProcessRunner runner,
        IBrowserProcessProbe? browserProbe = null)
    {
        var resolver = new MediaSourceResolver(
        [
            new YouTubeSourceStrategy(),
            new SoundCloudSourceStrategy(),
            new BandcampAndFreeAudioStrategy(),
            new SpotifyMetadataBridgeStrategy(new FakeSpotifyMetadataProvider()),
            new FallbackGenericStrategy()
        ]);

        return new YtDlpEngine(
            runner,
            new YtDlpArgumentBuilder(),
            new YtDlpProgressParser(),
            new StagingWorkspaceManager(),
            resolver,
            new AuthStrategyFactory(browserProbe ?? new FakeBrowserProbe(isRunning: false)),
            new YtDlpErrorClassifier());
    }

    private static string GetStagingDirectory(ExternalProcessRequest request)
    {
        var arguments = request.Arguments.ToList();
        var outputIndex = arguments.IndexOf("-o");

        Assert.True(outputIndex >= 0, "No se encontró el argumento -o.");
        Assert.True(outputIndex + 1 < arguments.Count, "El argumento -o no tiene valor.");

        var template = arguments[outputIndex + 1];
        var directory = Path.GetDirectoryName(template);

        Assert.False(string.IsNullOrWhiteSpace(directory), "La plantilla -o no tiene carpeta.");
        return directory;
    }

    private sealed class FakeProcessRunner : IExternalProcessRunner
    {
        private readonly Func<
            ExternalProcessRequest,
            Action<string>?,
            ExternalProcessResult> _handler;

        public FakeProcessRunner(
            Func<ExternalProcessRequest, Action<string>?, ExternalProcessResult> handler)
        {
            _handler = handler;
        }

        public Task<ExternalProcessResult> RunAsync(
            ExternalProcessRequest request,
            Action<string>? onStandardOutputLine = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_handler(request, onStandardOutputLine));
    }

    private sealed class FakeBrowserProbe(bool isRunning) : IBrowserProcessProbe
    {
        public bool IsRunning(string browserKey) => isRunning;
    }

    private sealed class FakeSpotifyMetadataProvider : ISpotifyMetadataProvider
    {
        public Task<SpotifyMetadata?> GetMetadataAsync(
            Uri uri,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<SpotifyMetadata?>(new SpotifyMetadata("Track", "Artist"));
    }

    private sealed class CollectingProgress : IProgress<DownloadProgress>
    {
        public List<DownloadProgress> Values { get; } = [];

        public void Report(DownloadProgress value) => Values.Add(value);
    }
}
