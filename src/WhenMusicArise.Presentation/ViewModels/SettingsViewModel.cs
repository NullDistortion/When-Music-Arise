using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using WhenMusicArise.Application.Settings;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;
using WhenMusicArise.Presentation.Messages;
using WhenMusicArise.Presentation.Services;

namespace WhenMusicArise.Presentation.ViewModels;

public sealed partial class SettingsViewModel : ViewModelBase
{
    private readonly IAppSettingsService _settingsService;
    private readonly IFilePickerService _filePickerService;
    private readonly IConfirmationService _confirmationService;

    private bool _isLoaded;
    private bool _isSynchronizingAuthOptions;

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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBrowserAuthSelected))]
    [NotifyPropertyChangedFor(nameof(IsCookiesFileAuthSelected))]
    [NotifyPropertyChangedFor(nameof(IsAnonymousAuthSelected))]
    private AuthModeOption _selectedAuthModeOption;

    [ObservableProperty]
    private BrowserOption _selectedBrowserOption;

    public SettingsViewModel(
        IAppSettingsService settingsService,
        IFilePickerService filePickerService,
        IConfirmationService confirmationService)
    {
        _settingsService = settingsService;
        _filePickerService = filePickerService;
        _confirmationService = confirmationService;
        DefaultConfigDirectory = _settingsService.DefaultConfigDirectory;

        AuthModeOptions =
        [
            new(
                PreferredAuthMode.Anonymous,
                "Anónimo (por defecto)",
                "No envía cookies. Funciona con la mayoría del contenido público."),
            new(
                PreferredAuthMode.BrowserCookies,
                "Cookies del navegador",
                "Reutiliza la sesión del navegador. Recomendado: Firefox en Windows."),
            new(
                PreferredAuthMode.CookiesFile,
                "Archivo cookies.txt",
                "Usa un archivo exportado manualmente desde una cuenta secundaria.")
        ];

        BrowserOptions =
        [
            new("firefox", "Firefox (recomendado)"),
            new("chrome", "Chrome"),
            new("edge", "Edge"),
            new("brave", "Brave"),
            new("chromium", "Chromium"),
            new("opera", "Opera"),
            new("vivaldi", "Vivaldi"),
            new("safari", "Safari")
        ];

        _selectedAuthModeOption = AuthModeOptions[0];
        _selectedBrowserOption = BrowserOptions[0];
    }

    public IReadOnlyList<AuthModeOption> AuthModeOptions { get; }

    public IReadOnlyList<BrowserOption> BrowserOptions { get; }

    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    public bool HasErrorMessage => !string.IsNullOrWhiteSpace(ErrorMessage);

    public string DefaultConfigDirectoryHint => $"Predeterminada: {DefaultConfigDirectory}";

    public bool IsAnonymousAuthSelected =>
        SelectedAuthModeOption.Value == PreferredAuthMode.Anonymous;

    public bool IsBrowserAuthSelected =>
        SelectedAuthModeOption.Value == PreferredAuthMode.BrowserCookies;

    public bool IsCookiesFileAuthSelected =>
        SelectedAuthModeOption.Value == PreferredAuthMode.CookiesFile;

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

        if (!ValidateAuthenticationSettings())
        {
            return;
        }

        IsBusy = true;
        ClearFeedback();

        try
        {
            // La vista de Descargas guarda estas preferencias al instante. Se
            // conservan las más recientes para que guardar el acceso o las
            // rutas no las revierta a valores antiguos.
            var persisted = await _settingsService.LoadAsync(cancellationToken);
            Settings.NamingFormat = persisted.NamingFormat;
            Settings.PreferredQualityTier = persisted.PreferredQualityTier;
            Settings.PreferredOutputFormat = persisted.PreferredOutputFormat;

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
            "Se eliminarán todos los ajustes guardados (rutas, saludo, preferencias de " +
            "descarga y acceso) y se volverá a la carpeta de configuración predeterminada.\n\n" +
            "¿Deseas continuar?",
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
    private async Task BrowseCookiesFileAsync(CancellationToken cancellationToken)
    {
        var selected = await _filePickerService.PickCookiesFileAsync(
            "Seleccionar archivo cookies.txt",
            Settings.CookiesFilePath,
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(selected))
        {
            ReplaceSettings(settings => settings.CookiesFilePath = selected);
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

    partial void OnSettingsChanged(AppSettings value) => SynchronizeAuthOptions();

    partial void OnSelectedAuthModeOptionChanged(AuthModeOption value)
    {
        if (_isSynchronizingAuthOptions || value is null)
        {
            return;
        }

        Settings.PreferredAuthMode = value.Value;
    }

    partial void OnSelectedBrowserOptionChanged(BrowserOption value)
    {
        if (_isSynchronizingAuthOptions || value is null)
        {
            return;
        }

        Settings.BrowserForCookies = value.Key;
    }

    private void SynchronizeAuthOptions()
    {
        _isSynchronizingAuthOptions = true;
        try
        {
            SelectedAuthModeOption = AuthModeOptions.FirstOrDefault(
                option => option.Value == Settings.PreferredAuthMode)
                ?? AuthModeOptions[0];

            SelectedBrowserOption = BrowserOptions.FirstOrDefault(
                option => string.Equals(
                    option.Key,
                    Settings.BrowserForCookies,
                    StringComparison.OrdinalIgnoreCase))
                ?? BrowserOptions[0];
        }
        finally
        {
            _isSynchronizingAuthOptions = false;
        }
    }

    private bool ValidateAuthenticationSettings()
    {
        if (Settings.PreferredAuthMode == PreferredAuthMode.BrowserCookies)
        {
            var browser = SelectedBrowserOption?.Key ?? "firefox";
            Settings.BrowserForCookies = browser;
            return true;
        }

        if (Settings.PreferredAuthMode != PreferredAuthMode.CookiesFile)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(Settings.CookiesFilePath))
        {
            ErrorMessage = "Selecciona un archivo cookies.txt o cambia el modo de acceso a " +
                           "«Anónimo» o «Cookies del navegador».";
            return false;
        }

        if (!File.Exists(Settings.CookiesFilePath.Trim()))
        {
            ErrorMessage = $"El archivo de cookies no existe: {Settings.CookiesFilePath.Trim()}";
            return false;
        }

        Settings.CookiesFilePath = Settings.CookiesFilePath.Trim();
        return true;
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

/// <summary>Modo de acceso a contenido restringido.</summary>
public sealed record AuthModeOption(
    PreferredAuthMode Value,
    string Label,
    string Description);

/// <summary>Navegador cuya sesión se reutilizará para extraer cookies.</summary>
public sealed record BrowserOption(string Key, string Label);
