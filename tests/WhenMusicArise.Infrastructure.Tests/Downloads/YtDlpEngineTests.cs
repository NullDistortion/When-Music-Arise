using System.ComponentModel;
using WhenMusicArise.Application.Processes;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;
using WhenMusicArise.Infrastructure.Downloads;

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
    public async Task DownloadAsync_failure_keeps_output_clean_and_reports_error()
    {
        var runner = new FakeProcessRunner((_, _) =>
            new ExternalProcessResult(1, string.Empty, "ERROR: Video unavailable", false));

        var result = await CreateEngine(runner).DownloadAsync(
            new DownloadRequest("https://www.youtube.com/watch?v=abc123", _outputDirectory));

        Assert.False(result.Succeeded);
        Assert.False(result.WasCanceled);
        Assert.NotNull(result.ErrorMessage);
        Assert.Contains("Video unavailable", result.ErrorMessage, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFiles(_outputDirectory, "*.mp3"));
        Assert.False(Directory.Exists(
            Path.Combine(_outputDirectory, StagingWorkspaceManager.StagingDirectoryName)));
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
                CookiesFilePath: missingCookies));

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

    private static YtDlpEngine CreateEngine(IExternalProcessRunner runner) =>
        new(
            runner,
            new YtDlpArgumentBuilder(),
            new YtDlpProgressParser(),
            new StagingWorkspaceManager());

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

    private sealed class CollectingProgress : IProgress<DownloadProgress>
    {
        public List<DownloadProgress> Values { get; } = [];

        public void Report(DownloadProgress value) => Values.Add(value);
    }
}
