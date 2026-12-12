using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using WhenMusicArise.Application.Settings;
using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;
using WhenMusicArise.Presentation.Messages;

namespace WhenMusicArise.Presentation.ViewModels;

public sealed partial class DownloadsViewModel : ViewModelBase
{
    private readonly IDownloadEngine _downloadEngine;
    private readonly IAppSettingsService _settingsService;
    private readonly IMediaSourceResolver _sourceResolver;
    private readonly ITaggerStrategyResolver _taggerResolver;
    private readonly SemaphoreSlim _preferenceSaveLock = new(1, 1);

    private CancellationTokenSource? _downloadCancellation;
    private bool _isApplyingSettings;

    public DownloadsViewModel(
        IDownloadEngine downloadEngine,
        IAppSettingsService settingsService,
        IMediaSourceResolver sourceResolver,
        ITaggerStrategyResolver taggerResolver)
    {
        _downloadEngine = downloadEngine
            ?? throw new ArgumentNullException(nameof(downloadEngine));
        _settingsService = settingsService
            ?? throw new ArgumentNullException(nameof(settingsService));
        _sourceResolver = sourceResolver
            ?? throw new ArgumentNullException(nameof(sourceResolver));
        _taggerResolver = taggerResolver
            ?? throw new ArgumentNullException(nameof(taggerResolver));

        NamingFormatOptions =
        [
            new(
                FileNamingFormat.ArtistAndTrack,
                "Artista - Canción",
                "Recomendado. Usa el artista y el título del audio."),
            new(
                FileNamingFormat.ArtistTrackAndAlbum,
                "Artista - Canción - Álbum",
                "Añade el álbum solo cuando existe el metadato."),
            new(
                FileNamingFormat.TrackOnly,
                "Canción",
                "Solo el título. Si se repite, se añade (1), (2)…")
        ];

        QualityOptions =
        [
            new(
                AudioQualityTier.Maximum,
                "Máxima",
                "Mejor calidad disponible en la fuente."),
            new(
                AudioQualityTier.Balanced,
                "Equilibrada",
                "Buen equilibrio entre calidad y tamaño."),
            new(
                AudioQualityTier.Lightweight,
                "Ligera",
                "Menor consumo de datos y archivos más pequeños.")
        ];

        OutputFormatOptions =
        [
            new(
                AudioOutputFormat.Mp3,
                "MP3",
                "Compatible con cualquier reproductor."),
            new(
                AudioOutputFormat.NativeBest,
                "Original",
                "Conserva el formato nativo (Opus/M4A) sin recodificar.")
        ];

        _selectedNamingFormatOption = NamingFormatOptions[0];
        _selectedQualityOption = QualityOptions[0];
        _selectedOutputFormatOption = OutputFormatOptions[0];
    }

    public string Title => "Descargas";

    public string Description =>
        "Pega un enlace de YouTube, YouTube Music, SoundCloud, Bandcamp, Archive.org, " +
        "Jamendo o Spotify y sigue el progreso hasta el archivo final.";

    public IReadOnlyList<NamingFormatOption> NamingFormatOptions { get; }

    public IReadOnlyList<QualityOption> QualityOptions { get; }

    public IReadOnlyList<OutputFormatOption> OutputFormatOptions { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DownloadCommand))]
    [NotifyPropertyChangedFor(nameof(DetectedPlatform))]
    [NotifyPropertyChangedFor(nameof(HasDetectedPlatform))]
    [NotifyPropertyChangedFor(nameof(SourceNotice))]
    [NotifyPropertyChangedFor(nameof(HasSourceNotice))]
    private string _url = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsTrackOnlySelected))]
    private NamingFormatOption _selectedNamingFormatOption;

    [ObservableProperty]
    private QualityOption _selectedQualityOption;

    [ObservableProperty]
    private OutputFormatOption _selectedOutputFormatOption;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DownloadCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelDownloadCommand))]
    private bool _isDownloading;

    [ObservableProperty]
    private double _progressPercentage;

    [ObservableProperty]
    private string _statusMessage = "Listo para descargar.";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _errorMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasErrorActionHint))]
    private string? _errorActionHint;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasErrorActionHint))]
    private bool _canConfigureAuthentication;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasOutputFile))]
    private string? _outputSummary;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsStandardLayout))]
    [NotifyPropertyChangedFor(nameof(IsBentoLayout))]
    [NotifyPropertyChangedFor(nameof(IsCompactLayout))]
    private AppLayoutMode _layoutMode = AppLayoutMode.Standard;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool HasErrorActionHint =>
        CanConfigureAuthentication || !string.IsNullOrWhiteSpace(ErrorActionHint);

    public bool HasOutputFile => !string.IsNullOrWhiteSpace(OutputSummary);

    public bool IsStandardLayout => LayoutMode == AppLayoutMode.Standard;

    public bool IsBentoLayout => LayoutMode == AppLayoutMode.BentoGrid;

    public bool IsCompactLayout => LayoutMode == AppLayoutMode.CompactPlayer;

    public bool IsTrackOnlySelected =>
        SelectedNamingFormatOption.Value == FileNamingFormat.TrackOnly;

    public bool CanDownload => !IsDownloading && !string.IsNullOrWhiteSpace(Url);

    public bool CanCancelDownload => IsDownloading;

    public string? DetectedPlatform
    {
        get
        {
            if (!Uri.TryCreate(Url.Trim(), UriKind.Absolute, out var uri))
            {
                return null;
            }

            return _sourceResolver.TryResolve(uri)?.PlatformName;
        }
    }

    public bool HasDetectedPlatform => !string.IsNullOrWhiteSpace(DetectedPlatform);

    public string? SourceNotice =>
        string.Equals(DetectedPlatform, "Spotify", StringComparison.OrdinalIgnoreCase)
            ? "Spotify no se descarga directamente: se buscará el contenido equivalente en " +
              "YouTube Music. Revisa el resultado antes de etiquetarlo."
            : null;

    public bool HasSourceNotice => SourceNotice is not null;

    /// <summary>
    /// Aplica la configuración cargada por la ventana principal para que los
    /// selectores reflejen las preferencias guardadas.
    /// </summary>
    public void ApplySettings(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        _isApplyingSettings = true;
        try
        {
            SelectedNamingFormatOption = FindOption(
                NamingFormatOptions,
                settings.NamingFormat,
                option => option.Value);

            SelectedQualityOption = FindOption(
                QualityOptions,
                settings.PreferredQualityTier,
                option => option.Value);

            SelectedOutputFormatOption = FindOption(
                OutputFormatOptions,
                settings.PreferredOutputFormat,
                option => option.Value);
        }
        finally
        {
            _isApplyingSettings = false;
        }
    }

    /// <summary>
    /// Propaga el layout del tema activo. La lógica de descarga es compartida
    /// por las tres vistas.
    /// </summary>
    public void ApplyTheme(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        LayoutMode = theme.LayoutMode;
    }

    [RelayCommand(CanExecute = nameof(CanDownload))]
    private async Task DownloadAsync(CancellationToken cancellationToken)
    {
        if (!IsValidUrl(Url))
        {
            ErrorMessage = "Introduce una URL válida que comience por http:// o https://.";
            return;
        }

        ResetFeedback();
        ProgressPercentage = 0;
        StatusMessage = "Preparando la descarga…";
        IsDownloading = true;

        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _downloadCancellation = cancellation;

        try
        {
            var settings = await _settingsService.LoadAsync(cancellation.Token);
            if (string.IsNullOrWhiteSpace(settings.DownloadDirectory))
            {
                ErrorMessage = "Configura una carpeta de descarga antes de continuar.";
                StatusMessage = "Descarga no iniciada.";
                return;
            }

            var namingFormat = SelectedNamingFormatOption.Value;
            var quality = SelectedQualityOption.Value;
            var outputFormat = SelectedOutputFormatOption.Value;

            if (settings.NamingFormat != namingFormat ||
                settings.PreferredQualityTier != quality ||
                settings.PreferredOutputFormat != outputFormat)
            {
                settings.NamingFormat = namingFormat;
                settings.PreferredQualityTier = quality;
                settings.PreferredOutputFormat = outputFormat;
                await _settingsService.SaveAsync(settings, cancellation.Token);
            }

            var request = new DownloadRequest(
                Url.Trim(),
                settings.DownloadDirectory,
                namingFormat,
                settings.CookiesFilePath,
                quality,
                outputFormat,
                settings.PreferredAuthMode,
                settings.BrowserForCookies);

            var progress = new Progress<DownloadProgress>(ApplyProgress);
            var result = await _downloadEngine.DownloadAsync(
                request,
                progress,
                cancellation.Token);

            // Desactiva la recepción de progreso tardío antes de fijar el estado final.
            _downloadCancellation = null;

            if (result.WasCanceled)
            {
                StatusMessage = "Descarga cancelada.";
                ProgressPercentage = 0;
            }
            else if (!result.Succeeded)
            {
                ErrorMessage = result.ErrorMessage
                    ?? "El motor de descarga no pudo completar la operación.";
                ErrorActionHint = result.ActionHint;
                CanConfigureAuthentication = result.RequiresAuthenticationSetup;
                StatusMessage = "La descarga falló.";
                ProgressPercentage = 0;
            }
            else
            {
                OutputSummary = FormatOutputSummary(result);
                var fileCount = result.OutputFilePaths?.Count ?? 1;
                StatusMessage = fileCount == 1
                    ? "Descarga completada. El archivo está listo."
                    : $"Descarga completada. {fileCount} archivos guardados.";
                ProgressPercentage = 100;

                await TryLaunchTaggerAsync(settings, result, cancellation.Token);
            }
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Descarga cancelada.";
            ProgressPercentage = 0;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"No se pudo completar la descarga: {ex.Message}";
            StatusMessage = "La descarga falló.";
            ProgressPercentage = 0;
        }
        finally
        {
            _downloadCancellation = null;
            IsDownloading = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanCancelDownload))]
    private void CancelDownload() => _downloadCancellation?.Cancel();

    [RelayCommand]
    private void OpenAuthenticationSettings() =>
        WeakReferenceMessenger.Default.Send(new OpenSettingsMessage());

    partial void OnSelectedNamingFormatOptionChanged(NamingFormatOption value) =>
        SavePreferencesIfNeeded();

    partial void OnSelectedQualityOptionChanged(QualityOption value) =>
        SavePreferencesIfNeeded();

    partial void OnSelectedOutputFormatOptionChanged(OutputFormatOption value) =>
        SavePreferencesIfNeeded();

    private void SavePreferencesIfNeeded()
    {
        if (_isApplyingSettings)
        {
            return;
        }

        _ = SaveDownloadPreferencesAsync();
    }

    private async Task SaveDownloadPreferencesAsync()
    {
        try
        {
            await _preferenceSaveLock.WaitAsync();
            try
            {
                var settings = await _settingsService.LoadAsync();
                settings.NamingFormat = SelectedNamingFormatOption.Value;
                settings.PreferredQualityTier = SelectedQualityOption.Value;
                settings.PreferredOutputFormat = SelectedOutputFormatOption.Value;
                await _settingsService.SaveAsync(settings);
            }
            finally
            {
                _preferenceSaveLock.Release();
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"No se pudo guardar la preferencia de descarga: {ex.Message}";
        }
    }

    private void ApplyProgress(DownloadProgress progress)
    {
        if (_downloadCancellation is null)
        {
            return;
        }

        ProgressPercentage = progress.Percentage;

        if (!string.IsNullOrWhiteSpace(progress.StatusMessage))
        {
            StatusMessage = progress.StatusMessage;
        }
    }

    private async Task TryLaunchTaggerAsync(
        AppSettings settings,
        DownloadResult result,
        CancellationToken cancellationToken)
    {
        if (!settings.AutoLaunchTagger)
        {
            return;
        }

        IReadOnlyList<string> completedFiles = result.OutputFilePaths is { Count: > 0 }
            ? result.OutputFilePaths
            : string.IsNullOrWhiteSpace(result.OutputFilePath)
                ? []
                : [result.OutputFilePath!];

        try
        {
            var strategy = _taggerResolver.Resolve(
                settings.SelectedTaggerId,
                settings.TaggerExecutablePath);

            await strategy.LaunchAsync(
                settings.TaggerExecutablePath,
                settings.DownloadDirectory,
                completedFiles,
                cancellationToken);

            StatusMessage += $" Etiquetador: {strategy.DisplayName}.";
        }
        catch (OperationCanceledException)
        {
            StatusMessage += " Etiquetado cancelado.";
        }
        catch (Exception ex)
        {
            // El etiquetado es un extra: nunca convierte una descarga correcta
            // en un fallo de la operación principal.
            StatusMessage += $" No se pudo ejecutar el etiquetador: {ex.Message}";
        }
    }

    private void ResetFeedback()
    {
        ErrorMessage = null;
        ErrorActionHint = null;
        CanConfigureAuthentication = false;
        OutputSummary = null;
    }

    private static string FormatOutputSummary(DownloadResult result)
    {
        if (result.OutputFilePaths is { Count: > 1 })
        {
            return string.Join(Environment.NewLine, result.OutputFilePaths);
        }

        return result.OutputFilePath ?? string.Empty;
    }

    private static T FindOption<T, TValue>(
        IEnumerable<T> options,
        TValue value,
        Func<T, TValue> selector)
        where T : class
        where TValue : struct, Enum =>
        options.FirstOrDefault(option => EqualityComparer<TValue>.Default.Equals(selector(option), value))
        ?? options.First();

    private static bool IsValidUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            !Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri))
        {
            return false;
        }

        return string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// Opción presentada en el selector de formato de nombre.
/// </summary>
public sealed record NamingFormatOption(
    FileNamingFormat Value,
    string Label,
    string Description);

/// <summary>
/// Opción presentada en el selector de calidad de audio.
/// </summary>
public sealed record QualityOption(
    AudioQualityTier Value,
    string Label,
    string Description);

/// <summary>
/// Opción presentada en el selector de formato de salida.
/// </summary>
public sealed record OutputFormatOption(
    AudioOutputFormat Value,
    string Label,
    string Description);
