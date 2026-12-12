using System.ComponentModel;
using WhenMusicArise.Application.Processes;
using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Infrastructure.Downloads;

/// <summary>
/// Motor basado en <c>yt-dlp</c>: descarga en staging, convierte a MP3 y
/// promueve el archivo final de forma atómica.
/// </summary>
public sealed class YtDlpEngine : IDownloadEngine
{
    public const string DefaultExecutableName = "yt-dlp";

    private readonly IExternalProcessRunner _processRunner;
    private readonly YtDlpArgumentBuilder _argumentBuilder;
    private readonly YtDlpProgressParser _progressParser;
    private readonly StagingWorkspaceManager _stagingManager;
    private readonly string _executablePath;

    public YtDlpEngine(
        IExternalProcessRunner processRunner,
        YtDlpArgumentBuilder argumentBuilder,
        YtDlpProgressParser progressParser,
        StagingWorkspaceManager stagingManager,
        string executablePath = DefaultExecutableName)
    {
        _processRunner = processRunner
            ?? throw new ArgumentNullException(nameof(processRunner));
        _argumentBuilder = argumentBuilder
            ?? throw new ArgumentNullException(nameof(argumentBuilder));
        _progressParser = progressParser
            ?? throw new ArgumentNullException(nameof(progressParser));
        _stagingManager = stagingManager
            ?? throw new ArgumentNullException(nameof(stagingManager));

        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);
        _executablePath = executablePath;
    }

    public async Task<DownloadResult> DownloadAsync(
        DownloadRequest request,
        IProgress<DownloadProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!TryValidateRequest(request, out var validationError))
        {
            ReportFailure(progress, validationError);
            return DownloadResult.Failure(validationError);
        }

        if (cancellationToken.IsCancellationRequested)
        {
            ReportCanceled(progress);
            return DownloadResult.Canceled();
        }

        if (!TryResolvePaths(
                request,
                out var outputDirectory,
                out var cookiesFilePath,
                out var pathError))
        {
            ReportFailure(progress, pathError);
            return DownloadResult.Failure(pathError);
        }

        if (cookiesFilePath is not null && !File.Exists(cookiesFilePath))
        {
            var message = $"No se encontró el archivo de cookies: {cookiesFilePath}";
            ReportFailure(progress, message);
            return DownloadResult.Failure(message);
        }

        try
        {
            Directory.CreateDirectory(outputDirectory);
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            var message = $"No se pudo crear la carpeta de destino: {ex.Message}";
            ReportFailure(progress, message);
            return DownloadResult.Failure(message);
        }

        StagingWorkspace workspace;
        try
        {
            workspace = _stagingManager.Create(outputDirectory);
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            var message = $"No se pudo preparar la carpeta temporal: {ex.Message}";
            ReportFailure(progress, message);
            return DownloadResult.Failure(message);
        }

        await using (workspace)
        {
            var engineRequest = request with
            {
                Url = request.Url.Trim(),
                OutputDirectory = outputDirectory,
                CookiesFilePath = cookiesFilePath
            };

            var arguments = _argumentBuilder.Build(engineRequest, workspace.WorkingDirectory);

            ReportProgress(
                progress,
                new DownloadProgress(
                    DownloadStage.Initializing,
                    0,
                    "Preparando la descarga…"));

            ExternalProcessResult processResult;
            try
            {
                processResult = await _processRunner.RunAsync(
                    new ExternalProcessRequest(
                        _executablePath,
                        arguments,
                        outputDirectory),
                    line =>
                    {
                        if (_progressParser.TryParse(line, out var parsed))
                        {
                            ReportProgress(progress, parsed);
                        }
                    },
                    cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                ReportCanceled(progress);
                return DownloadResult.Canceled();
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
            {
                var message = $"No se pudo ejecutar el motor de descarga: {ex.Message}";
                ReportFailure(progress, message);
                return DownloadResult.Failure(message);
            }

            if (processResult.WasCanceled)
            {
                ReportCanceled(progress);
                return DownloadResult.Canceled();
            }

            if (processResult.ExitCode != 0)
            {
                var message = BuildErrorMessage(processResult);
                ReportFailure(progress, message);
                return DownloadResult.Failure(message);
            }

            string? downloadedFile;
            try
            {
                downloadedFile = FindDownloadedAudioFile(workspace.WorkingDirectory);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                var message = $"No se pudo inspeccionar el staging: {ex.Message}";
                ReportFailure(progress, message);
                return DownloadResult.Failure(message);
            }

            if (downloadedFile is null)
            {
                const string message =
                    "yt-dlp terminó correctamente pero no generó ningún archivo MP3.";
                ReportFailure(progress, message);
                return DownloadResult.Failure(message);
            }

            ReportProgress(
                progress,
                new DownloadProgress(
                    DownloadStage.Finalizing,
                    100,
                    "Moviendo el archivo a la carpeta de descargas…"));

            try
            {
                var finalPath = workspace.Promote(downloadedFile);
                ReportProgress(
                    progress,
                    new DownloadProgress(
                        DownloadStage.Completed,
                        100,
                        "Descarga completada.",
                        finalPath));

                return DownloadResult.Success(finalPath);
            }
            catch (Exception ex) when (
                ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                var message = $"No se pudo mover el archivo descargado: {ex.Message}";
                ReportFailure(progress, message);
                return DownloadResult.Failure(message);
            }
        }
    }

    private static bool TryValidateRequest(
        DownloadRequest request,
        out string errorMessage)
    {
        if (string.IsNullOrWhiteSpace(request.Url) ||
            !Uri.TryCreate(request.Url.Trim(), UriKind.Absolute, out var uri) ||
            (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
             !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
        {
            errorMessage = "La URL no es válida. Debe comenzar por http:// o https://.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(request.OutputDirectory))
        {
            errorMessage = "No se configuró una carpeta de descarga.";
            return false;
        }

        if (!Enum.IsDefined(request.NamingFormat))
        {
            errorMessage = "El formato de nombrado no es válido.";
            return false;
        }

        errorMessage = string.Empty;
        return true;
    }

    private static bool TryResolvePaths(
        DownloadRequest request,
        out string outputDirectory,
        out string? cookiesFilePath,
        out string errorMessage)
    {
        try
        {
            outputDirectory = Path.GetFullPath(request.OutputDirectory.Trim());
            cookiesFilePath = string.IsNullOrWhiteSpace(request.CookiesFilePath)
                ? null
                : Path.GetFullPath(request.CookiesFilePath.Trim());
            errorMessage = string.Empty;
            return true;
        }
        catch (Exception ex) when (
            ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            outputDirectory = string.Empty;
            cookiesFilePath = null;
            errorMessage = $"La ruta configurada no es válida: {ex.Message}";
            return false;
        }
    }

    private static string? FindDownloadedAudioFile(string workspaceDirectory) =>
        Directory
            .EnumerateFiles(workspaceDirectory, "*.mp3", SearchOption.AllDirectories)
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();

    private static string BuildErrorMessage(ExternalProcessResult result)
    {
        var errorText = string.IsNullOrWhiteSpace(result.StandardError)
            ? result.StandardOutput
            : result.StandardError;

        var lines = errorText.Split(
            new[] { '\r', '\n' },
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var detail = string.Join(" ", lines.TakeLast(4));

        return string.IsNullOrWhiteSpace(detail)
            ? $"yt-dlp finalizó con código {result.ExitCode}."
            : $"yt-dlp finalizó con código {result.ExitCode}: {detail}";
    }

    private static void ReportProgress(
        IProgress<DownloadProgress>? progress,
        DownloadProgress value) =>
        progress?.Report(value);

    private static void ReportFailure(
        IProgress<DownloadProgress>? progress,
        string message) =>
        ReportProgress(
            progress,
            new DownloadProgress(DownloadStage.Failed, 0, message));

    private static void ReportCanceled(IProgress<DownloadProgress>? progress) =>
        ReportProgress(
            progress,
            new DownloadProgress(DownloadStage.Cancelled, 0, "Descarga cancelada."));
}
