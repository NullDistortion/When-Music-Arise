using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using WhenMusicArise.Application.Settings;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Presentation.Messages;
using WhenMusicArise.Presentation.Services;

namespace WhenMusicArise.Presentation.ViewModels;

public sealed partial class SettingsViewModel : ViewModelBase
{
    private readonly IAppSettingsService _settingsService;
    private readonly IFilePickerService _filePickerService;
    private readonly IConfirmationService _confirmationService;

    private bool _isLoaded;

    [ObservableProperty]
    private AppSettings _settings = new();

    [ObservableProperty]
    private string _configDirectory = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DefaultConfigDirectoryHint))]
    private string _defaultConfigDirectory = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatusMessage))]
    private string? _statusMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasErrorMessage))]
    private string? _errorMessage;

    public SettingsViewModel(
        IAppSettingsService settingsService,
        IFilePickerService filePickerService,
        IConfirmationService confirmationService)
    {
        _settingsService = settingsService;
        _filePickerService = filePickerService;
        _confirmationService = confirmationService;
        DefaultConfigDirectory = _settingsService.DefaultConfigDirectory;
    }

    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    public bool HasErrorMessage => !string.IsNullOrWhiteSpace(ErrorMessage);

    public string DefaultConfigDirectoryHint => $"Predeterminada: {DefaultConfigDirectory}";

    /// <summary>Carga los ajustes la primera vez que se abre la sección.</summary>
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        if (_isLoaded || IsBusy)
        {
            return;
        }

        IsBusy = true;
        ClearFeedback();

        try
        {
            var settings = await _settingsService.LoadAsync(cancellationToken);
            Settings = settings.Clone();
            ConfigDirectory = await _settingsService.GetActiveConfigDirectoryAsync(cancellationToken);
            _isLoaded = true;
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Carga de configuración cancelada.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"No se pudo cargar la configuración: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void ShowInfo(string message)
    {
        ClearFeedback();
        StatusMessage = message;
    }

    [RelayCommand]
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ClearFeedback();

        try
        {
            var activeDirectory = await _settingsService.SaveAsync(
                Settings,
                ConfigDirectory,
                cancellationToken);

            // Se recarga para reflejar valores normalizados (por ejemplo, la
            // carpeta de música sugerida cuando el campo estaba vacío).
            var savedSettings = await _settingsService.LoadAsync(cancellationToken);
            Settings = savedSettings.Clone();
            ConfigDirectory = activeDirectory;

            StatusMessage = "Configuración guardada. Los cambios ya están activos.";
            WeakReferenceMessenger.Default.Send(new SettingsSavedMessage(Settings));
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Guardado cancelado.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"No se pudo guardar la configuración: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ResetAsync(CancellationToken cancellationToken)
    {
        if (IsBusy)
        {
            return;
        }

        var confirmed = await _confirmationService.ConfirmAsync(
            "Restablecer configuración",
            "Se eliminarán todos los ajustes guardados (rutas, saludo y preferencias) " +
            "y se volverá a la carpeta de configuración predeterminada.\n\n¿Deseas continuar?",
            "Sí, restablecer",
            "Cancelar");

        if (!confirmed)
        {
            return;
        }

        IsBusy = true;
        ClearFeedback();

        try
        {
            var settings = await _settingsService.ResetAllAsync(cancellationToken);
            Settings = settings.Clone();
            ConfigDirectory = await _settingsService.GetActiveConfigDirectoryAsync(cancellationToken);

            StatusMessage = "Configuración restablecida a los valores de fábrica.";
            WeakReferenceMessenger.Default.Send(new SettingsSavedMessage(Settings));
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Restablecimiento cancelado.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"No se pudo restablecer la configuración: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task BrowseDownloadDirectoryAsync(CancellationToken cancellationToken)
    {
        var selected = await _filePickerService.PickFolderAsync(
            "Seleccionar carpeta de descarga",
            Settings.DownloadDirectory,
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(selected))
        {
            ReplaceSettings(settings => settings.DownloadDirectory = selected);
        }
    }

    [RelayCommand]
    private async Task BrowseTaggerExecutableAsync(CancellationToken cancellationToken)
    {
        var selected = await _filePickerService.PickExecutableAsync(
            "Seleccionar ejecutable del etiquetador",
            Settings.TaggerExecutablePath,
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(selected))
        {
            ReplaceSettings(settings => settings.TaggerExecutablePath = selected);
        }
    }

    [RelayCommand]
    private async Task BrowseConfigDirectoryAsync(CancellationToken cancellationToken)
    {
        var selected = await _filePickerService.PickFolderAsync(
            "Seleccionar carpeta de configuración",
            ConfigDirectory,
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(selected))
        {
            ConfigDirectory = selected;
        }
    }

    [RelayCommand]
    private void UseDefaultConfigDirectory()
    {
        ConfigDirectory = DefaultConfigDirectory;
    }

    private void ReplaceSettings(Action<AppSettings> update)
    {
        var updated = Settings.Clone();
        update(updated);
        Settings = updated;
    }

    private void ClearFeedback()
    {
        StatusMessage = null;
        ErrorMessage = null;
    }
}
