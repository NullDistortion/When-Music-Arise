using System.ComponentModel;
using System.Text.Json;
using WhenMusicArise.Application.Processes;
using WhenMusicArise.Domain;
using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Infrastructure.Downloads;

/// <summary>
/// Motor basado en <c>yt-dlp</c>: resuelve la fuente, aplica la autenticación,
/// descarga en staging, convierte a MP3 si se solicita y promueve los archivos
/// finales de forma atómica.
/// </summary>
public sealed class YtDlpEngine : IDownloadEngine
{
    public const string DefaultExecutableName = "yt-dlp";

    private const string Mp3Extension = ".mp3";

    private static readonly HashSet<string> AudioExtensions = new(
        [Mp3Extension, ".m4a", ".opus", ".ogg", ".webm", ".flac", ".wav", ".aac"],
        StringComparer.OrdinalIgnoreCase);

    private readonly IExternalProcessRunner _processRunner;
    private readonly YtDlpArgumentBuilder _argumentBuilder;
    private readonly YtDlpProgressParser _progressParser;
    private readonly StagingWorkspaceManager _stagingManager;
    private readonly IMediaSourceResolver _sourceResolver;
    private readonly IAuthStrategyFactory _authStrategyFactory;
    private readonly YtDlpErrorClassifier _errorClassifier;
    private readonly Func<string> _executablePathProvider;

    public YtDlpEngine(
        IExternalProcessRunner processRunner,
        YtDlpArgumentBuilder argumentBuilder,
        YtDlpProgressParser progressParser,
        StagingWorkspaceManager stagingManager,
        IMediaSourceResolver sourceResolver,
        IAuthStrategyFactory authStrategyFactory,
        YtDlpErrorClassifier errorClassifier,
        string executablePath = DefaultExecutableName)
        : this(
            processRunner,
            argumentBuilder,
            progressParser,
            stagingManager,
            sourceResolver,
            authStrategyFactory,
            errorClassifier,
            () => executablePath)
    {
    }

    /// <summary>
    /// Variante usada por la composición: resuelve el ejecutable en cada
    /// descarga para que una actualización del binario surta efecto sin
    /// reiniciar la aplicación.
    /// </summary>
    public YtDlpEngine(
        IExternalProcessRunner processRunner,
        YtDlpArgumentBuilder argumentBuilder,
        YtDlpProgressParser progressParser,
        StagingWorkspaceManager stagingManager,
        IMediaSourceResolver sourceResolver,
        IAuthStrategyFactory authStrategyFactory,
        YtDlpErrorClassifier errorClassifier,
        Func<string> executablePathProvider)
    {
        _processRunner = processRunner
            ?? throw new ArgumentNullException(nameof(processRunner));
        _argumentBuilder = argumentBuilder
            ?? throw new ArgumentNullException(nameof(argumentBuilder));
        _progressParser = progressParser
            ?? throw new ArgumentNullException(nameof(progressParser));
        _stagingManager = stagingManager
            ?? throw new ArgumentNullException(nameof(stagingManager));
        _sourceResolver = sourceResolver
            ?? throw new ArgumentNullException(nameof(sourceResolver));
        _authStrategyFactory = authStrategyFactory
            ?? throw new ArgumentNullException(nameof(authStrategyFactory));
        _errorClassifier = errorClassifier
            ?? throw new ArgumentNullException(nameof(errorClassifier));
        _executablePathProvider = executablePathProvider
            ?? throw new ArgumentNullException(nameof(executablePathProvider));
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

        if (!TryCreateAuthStrategy(
                request,
                cookiesFilePath,
                out var authStrategy,
                out var authError))
        {
            ReportFailure(progress, authError);
            return DownloadResult.Failure(authError);
        }

        AuthValidationResult authValidation;
        try
        {
            authValidation = await authStrategy
                .ValidateAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            ReportCanceled(progress);
            return DownloadResult.Canceled();
        }

        if (!authValidation.IsReady)
        {
            var message = authValidation.ErrorMessage
                ?? "La configuración de acceso y sesiones no es válida.";
            ReportFailure(progress, message);
            return DownloadResult.Failure(
                message,
                actionHint: null,
                requiresAuthenticationSetup: request.AuthMode != PreferredAuthMode.Anonymous);
        }

        ResolvedMediaRequest resolved;
        try
        {
            resolved = await _sourceResolver
                .ResolveAsync(
                    new Uri(request.Url.Trim()),
                    request.QualityTier,
                    request.OutputFormat,
                    cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            ReportCanceled(progress);
            return DownloadResult.Canceled();
        }
        catch (MediaSourceResolutionException ex)
        {
            ReportFailure(progress, ex.Message);
            return DownloadResult.Failure(ex.Message);
        }
        catch (Exception ex) when (
            ex is HttpRequestException or IOException or JsonException or
            InvalidOperationException or NotSupportedException or ArgumentException)
        {
            var message = $"No se pudo resolver el enlace: {ex.Message}";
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
                OutputDirectory = outputDirectory
            };

            var arguments = _argumentBuilder.Build(
                engineRequest,
                resolved,
                authStrategy.BuildArguments(),
                workspace.WorkingDirectory);

            ReportProgress(
                progress,
                new DownloadProgress(
                    DownloadStage.Initializing,
                    0,
                    string.IsNullOrWhiteSpace(resolved.InformationNotice)
                        ? $"Fuente detectada: {resolved.PlatformName}. Preparando la descarga…"
                        : resolved.InformationNotice));

            ExternalProcessResult processResult;
            try
            {
                var executablePath = _executablePathProvider();
                ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);

                processResult = await _processRunner.RunAsync(
                    new ExternalProcessRequest(
                        executablePath,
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
                var message = $"No se pudo ejecutar el motor de descarga: {ex.Message} " +
                              "Revisa Configuración > Estado del Motor para instalarlo o actualizarlo.";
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
                var classified = _errorClassifier.Classify(
                    CombineProcessOutput(processResult),
                    processResult.ExitCode);

                ReportFailure(progress, classified.ToUserMessage());
                return DownloadResult.Failure(classified);
            }

            string[] downloadedFiles;
            try
            {
                downloadedFiles = FindDownloadedAudioFiles(
                    workspace.WorkingDirectory,
                    resolved.OutputFormat);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                var message = $"No se pudo inspeccionar el staging: {ex.Message}";
                ReportFailure(progress, message);
                return DownloadResult.Failure(message);
            }

            if (downloadedFiles.Length == 0)
            {
                var message = resolved.OutputFormat == AudioOutputFormat.Mp3
                    ? "yt-dlp terminó correctamente pero no generó ningún archivo MP3."
                    : "yt-dlp terminó correctamente pero no generó ningún archivo de audio.";
                ReportFailure(progress, message);
                return DownloadResult.Failure(message);
            }

            ReportProgress(
                progress,
                new DownloadProgress(
                    DownloadStage.Finalizing,
                    100,
                    downloadedFiles.Length == 1
                        ? "Moviendo el archivo a la carpeta de descargas…"
                        : $"Moviendo {downloadedFiles.Length} archivos a la carpeta de descargas…"));

            try
            {
                var finalPaths = new List<string>(downloadedFiles.Length);
                foreach (var downloadedFile in downloadedFiles)
                {
                    finalPaths.Add(workspace.Promote(downloadedFile));
                }

                ReportProgress(
                    progress,
                    new DownloadProgress(
                        DownloadStage.Completed,
                        100,
                        finalPaths.Count == 1
                            ? "Descarga completada."
                            : $"Descarga completada. {finalPaths.Count} archivos guardados.",
                        finalPaths[0]));

                return DownloadResult.Success(finalPaths);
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

    private bool TryCreateAuthStrategy(
        DownloadRequest request,
        string? cookiesFilePath,
        out IAuthStrategy authStrategy,
        out string errorMessage)
    {
        try
        {
            authStrategy = _authStrategyFactory.Create(
                request.AuthMode,
                request.BrowserForCookies,
                cookiesFilePath);
            errorMessage = string.Empty;
            return true;
        }
        catch (ArgumentOutOfRangeException ex)
        {
            authStrategy = null!;
            errorMessage = $"La configuración de acceso y sesiones no es válida: {ex.Message}";
            return false;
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

        if (!Enum.IsDefined(request.QualityTier))
        {
            errorMessage = "El nivel de calidad no es válido.";
            return false;
        }

        if (!Enum.IsDefined(request.OutputFormat))
        {
            errorMessage = "El formato de audio no es válido.";
            return false;
        }

        if (!Enum.IsDefined(request.AuthMode))
        {
            errorMessage = "El modo de autenticación no es válido.";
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

            // Solo se resuelve la ruta de cookies cuando el modo activo la usa,
            // para que una ruta antigua no bloquee las descargas anónimas o con
            // cookies del navegador.
            cookiesFilePath =
                request.AuthMode == PreferredAuthMode.CookiesFile &&
                !string.IsNullOrWhiteSpace(request.CookiesFilePath)
                    ? Path.GetFullPath(request.CookiesFilePath.Trim())
                    : null;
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

    private static string[] FindDownloadedAudioFiles(
        string workspaceDirectory,
        AudioOutputFormat outputFormat) =>
        Directory
            .EnumerateFiles(workspaceDirectory, "*", SearchOption.AllDirectories)
            .Where(file => outputFormat == AudioOutputFormat.Mp3
                ? string.Equals(
                    Path.GetExtension(file),
                    Mp3Extension,
                    StringComparison.OrdinalIgnoreCase)
                : AudioExtensions.Contains(Path.GetExtension(file)))
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static string CombineProcessOutput(ExternalProcessResult result)
    {
        if (string.IsNullOrWhiteSpace(result.StandardError))
        {
            return result.StandardOutput;
        }

        if (string.IsNullOrWhiteSpace(result.StandardOutput))
        {
            return result.StandardError;
        }

        return $"{result.StandardError}{Environment.NewLine}{result.StandardOutput}";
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
