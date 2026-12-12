using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WhenMusicArise.Application.Settings;
using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Presentation.ViewModels;

public sealed partial class DownloadsViewModel : ViewModelBase
{
    private readonly IDownloadEngine _downloadEngine;
    private readonly IAppSettingsService _settingsService;

    private CancellationTokenSource? _downloadCancellation;
    private bool _isApplyingSettings;

    public DownloadsViewModel(
        IDownloadEngine downloadEngine,
        IAppSettingsService settingsService)
    {
        _downloadEngine = downloadEngine
            ?? throw new ArgumentNullException(nameof(downloadEngine));
        _settingsService = settingsService
            ?? throw new ArgumentNullException(nameof(settingsService));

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

        _selectedNamingFormatOption = NamingFormatOptions[0];
    }

    public string Title => "Descargas";

    public string Description =>
        "Pega un enlace compatible con yt-dlp y sigue el progreso hasta el archivo final.";

    public IReadOnlyList<NamingFormatOption> NamingFormatOptions { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DownloadCommand))]
    private string _url = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsTrackOnlySelected))]
    private NamingFormatOption _selectedNamingFormatOption;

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
    [NotifyPropertyChangedFor(nameof(HasOutputFile))]
    private string? _outputFilePath;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool HasOutputFile => !string.IsNullOrWhiteSpace(OutputFilePath);

    public bool IsTrackOnlySelected =>
        SelectedNamingFormatOption.Value == FileNamingFormat.TrackOnly;

    public bool CanDownload => !IsDownloading && !string.IsNullOrWhiteSpace(Url);

    public bool CanCancelDownload => IsDownloading;

    /// <summary>
    /// Aplica la configuración cargada por la ventana principal para que el
    /// selector de nombrado refleje la preferencia guardada.
    /// </summary>
    public void ApplySettings(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ApplyNamingFormat(settings.NamingFormat);
    }

    [RelayCommand(CanExecute = nameof(CanDownload))]
    private async Task DownloadAsync(CancellationToken cancellationToken)
    {
        if (!IsValidUrl(Url))
        {
            ErrorMessage = "Introduce una URL válida que comience por http:// o https://.";
            return;
        }

        ErrorMessage = null;
        OutputFilePath = null;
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
            if (settings.NamingFormat != namingFormat)
            {
                settings.NamingFormat = namingFormat;
                await _settingsService.SaveAsync(settings, cancellation.Token);
            }

            var request = new DownloadRequest(
                Url.Trim(),
                settings.DownloadDirectory,
                namingFormat,
                settings.CookiesFilePath);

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
                StatusMessage = "La descarga falló.";
                ProgressPercentage = 0;
            }
            else
            {
                OutputFilePath = result.OutputFilePath;
                StatusMessage = "Descarga completada. El archivo está listo.";
                ProgressPercentage = 100;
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

    partial void OnSelectedNamingFormatOptionChanged(NamingFormatOption value)
    {
        if (_isApplyingSettings || value is null)
        {
            return;
        }

        _ = SaveNamingFormatPreferenceAsync(value.Value);
    }

    private async Task SaveNamingFormatPreferenceAsync(FileNamingFormat format)
    {
        try
        {
            var settings = await _settingsService.LoadAsync();
            if (settings.NamingFormat == format)
            {
                return;
            }

            settings.NamingFormat = format;
            await _settingsService.SaveAsync(settings);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"No se pudo guardar la preferencia de nombrado: {ex.Message}";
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

        if (!string.IsNullOrWhiteSpace(progress.OutputFilePath))
        {
            OutputFilePath = progress.OutputFilePath;
        }
    }

    private void ApplyNamingFormat(FileNamingFormat format)
    {
        var option = NamingFormatOptions.FirstOrDefault(candidate => candidate.Value == format)
            ?? NamingFormatOptions[0];

        if (SelectedNamingFormatOption == option)
        {
            return;
        }

        _isApplyingSettings = true;
        try
        {
            SelectedNamingFormatOption = option;
        }
        finally
        {
            _isApplyingSettings = false;
        }
    }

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
