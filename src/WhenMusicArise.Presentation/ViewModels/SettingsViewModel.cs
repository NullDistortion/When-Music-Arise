using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using WhenMusicArise.Application.Processes;
using WhenMusicArise.Application.Settings;
using WhenMusicArise.Domain.Contracts;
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
    private readonly IBinaryManager _binaryManager;
    private readonly IExternalLinkLauncher _linkLauncher;
    private readonly ITaggerStrategyResolver _taggerResolver;

    private bool _isLoaded;
    private bool _isSynchronizingAuthOptions;
    private bool _isSynchronizingTaggerOptions;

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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TaggerAvailabilityHint))]
    private TaggerStrategyOption _selectedTaggerOption;

    [ObservableProperty]
    private bool _isEngineBusy;

    [ObservableProperty]
    private double _engineProgress;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEngineStatusMessage))]
    private string? _engineStatusMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEngineErrorMessage))]
    private string? _engineErrorMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EngineUpdateActionLabel))]
    private bool _isEngineUpdateAvailable;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EngineUpdateActionLabel))]
    private string? _latestEngineVersion;

    [ObservableProperty]
    private IReadOnlyList<EngineStatusItem> _engineStatuses = [];

    [ObservableProperty]
    private string? _engineStatusSummary;

    public SettingsViewModel(
        IAppSettingsService settingsService,
        IFilePickerService filePickerService,
        IConfirmationService confirmationService,
        IBinaryManager binaryManager,
        IExternalLinkLauncher linkLauncher,
        ITaggerStrategyResolver taggerResolver,
        IEnumerable<IAudioTaggerStrategy> taggerStrategies)
    {
        _settingsService = settingsService;
        _filePickerService = filePickerService;
        _confirmationService = confirmationService;
        _binaryManager = binaryManager;
        _linkLauncher = linkLauncher;
        _taggerResolver = taggerResolver;
        DefaultConfigDirectory = _settingsService.DefaultConfigDirectory;

        TaggerStrategyOptions = taggerStrategies
            .Where(strategy => strategy is not null)
            .Select(strategy => new TaggerStrategyOption(
                strategy.Id,
                strategy.DisplayName,
                RequiresExecutable: !string.Equals(
                    strategy.Id,
                    TaggerStrategyIds.BuiltIn,
                    StringComparison.OrdinalIgnoreCase)))
            .ToList();

        if (TaggerStrategyOptions.Count == 0)
        {
            throw new InvalidOperationException(
                "No hay estrategias de etiquetado registradas.");
        }

        _selectedTaggerOption = TaggerStrategyOptions[0];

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

    public IReadOnlyList<TaggerStrategyOption> TaggerStrategyOptions { get; }

    public string TaggerAvailabilityHint
    {
        get
        {
            if (SelectedTaggerOption is null)
            {
                return string.Empty;
            }

            if (!SelectedTaggerOption.RequiresExecutable)
            {
                return "No requiere instalación. Completa Artista, Título y Álbum con " +
                       "TagLibSharp a partir de los metadatos y del nombre del archivo.";
            }

            var resolved = _taggerResolver.Resolve(
                SelectedTaggerOption.Id,
                Settings.TaggerExecutablePath);

            return string.Equals(
                resolved.Id,
                SelectedTaggerOption.Id,
                StringComparison.OrdinalIgnoreCase)
                ? $"Se usará {resolved.DisplayName} con el ejecutable configurado."
                : $"No se encontró el ejecutable configurado; se usará " +
                  $"{resolved.DisplayName} como alternativa segura.";
        }
    }

    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    public bool HasErrorMessage => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool HasEngineStatusMessage => !string.IsNullOrWhiteSpace(EngineStatusMessage);

    public bool HasEngineErrorMessage => !string.IsNullOrWhiteSpace(EngineErrorMessage);

    public string EngineUpdateActionLabel =>
        IsEngineUpdateAvailable && !string.IsNullOrWhiteSpace(LatestEngineVersion)
            ? $"Actualizar a v{LatestEngineVersion}"
            : "Actualizar motor";

    public string DefaultConfigDirectoryHint => $"Predeterminada: {DefaultConfigDirectory}";

    public string BinariesDirectory => _binaryManager.BinariesDirectory;

    public bool IsAnonymousAuthSelected =>
        SelectedAuthModeOption.Value == PreferredAuthMode.Anonymous;

    public bool IsBrowserAuthSelected =>
        SelectedAuthModeOption.Value == PreferredAuthMode.BrowserCookies;

    public bool IsCookiesFileAuthSelected =>
        SelectedAuthModeOption.Value == PreferredAuthMode.CookiesFile;

    /// <summary>Carga los ajustes la primera vez que se abre la sección.</summary>
    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return;
        }

        if (_isLoaded)
        {
            await RefreshEngineStatusAsync(cancellationToken);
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

            await LoadEngineStatusesAsync(cancellationToken);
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

    /// <summary>
    /// Vuelve a leer el estado de los binarios. La ventana principal lo usa
    /// después de actualizar el motor desde el aviso de inicio.
    /// </summary>
    public async Task RefreshEngineStatusAsync(CancellationToken cancellationToken = default)
    {
        if (IsEngineBusy)
        {
            return;
        }

        IsEngineBusy = true;
        try
        {
            await LoadEngineStatusesAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            EngineStatusMessage = "Consulta del estado del motor cancelada.";
        }
        catch (Exception ex)
        {
            EngineErrorMessage = $"No se pudo consultar el estado del motor: {ex.Message}";
        }
        finally
        {
            IsEngineBusy = false;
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
    private async Task CheckEngineUpdatesAsync(CancellationToken cancellationToken)
    {
        if (IsEngineBusy)
        {
            return;
        }

        IsEngineBusy = true;
        ClearEngineFeedback();

        try
        {
            var check = await _binaryManager.CheckForUpdatesAsync(
                force: true,
                cancellationToken);

            if (check.HasError)
            {
                EngineErrorMessage = check.ErrorMessage;
            }
            else
            {
                IsEngineUpdateAvailable = check.IsUpdateAvailable;
                LatestEngineVersion = check.LatestVersion;
                EngineStatusMessage = check.IsUpdateAvailable
                    ? $"Hay una nueva versión disponible: v{check.LatestVersion}. " +
                      "Pulsa «Actualizar motor» para instalarla con verificación SHA-256."
                    : BuildUpToDateMessage(check);
            }

            await LoadEngineStatusesAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            EngineStatusMessage = "Comprobación de actualizaciones cancelada.";
        }
        catch (Exception ex)
        {
            EngineErrorMessage = $"No se pudo comprobar el estado del motor: {ex.Message}";
        }
        finally
        {
            IsEngineBusy = false;
        }
    }

    [RelayCommand]
    private async Task RunBinaryActionAsync(
        BinaryKind kind,
        CancellationToken cancellationToken)
    {
        if (IsEngineBusy)
        {
            return;
        }

        if (kind != BinaryKind.YtDlp)
        {
            try
            {
                await _linkLauncher.OpenAsync(
                    _binaryManager.GetOfficialDownloadPage(kind),
                    cancellationToken);

                EngineStatusMessage =
                    $"Se abrió la página oficial de {GetShortName(kind)} en el navegador. " +
                    "Instálalo en la carpeta indicada o en el PATH y vuelve a comprobar el estado.";
            }
            catch (OperationCanceledException)
            {
                EngineStatusMessage = "Apertura de la página de descarga cancelada.";
            }
            catch (Exception ex)
            {
                EngineErrorMessage =
                    $"No se pudo abrir la página de descarga de {GetShortName(kind)}: {ex.Message}";
            }

            return;
        }

        await UpdateEngineAsync(cancellationToken);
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

            // Si el nombre del ejecutable permite inferir la herramienta, se
            // selecciona automáticamente para reducir errores de configuración.
            var inferred = _taggerResolver.Resolve(null, selected);
            if (!string.Equals(inferred.Id, TaggerStrategyIds.BuiltIn, StringComparison.OrdinalIgnoreCase))
            {
                var option = TaggerStrategyOptions.FirstOrDefault(
                    candidate => string.Equals(
                        candidate.Id,
                        inferred.Id,
                        StringComparison.OrdinalIgnoreCase));

                if (option is not null)
                {
                    SelectedTaggerOption = option;
                }
            }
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

    partial void OnSettingsChanged(AppSettings value)
    {
        SynchronizeAuthOptions();
        SynchronizeTaggerOptions();
    }

    partial void OnSelectedTaggerOptionChanged(TaggerStrategyOption value)
    {
        if (_isSynchronizingTaggerOptions || value is null)
        {
            return;
        }

        Settings.SelectedTaggerId = value.Id;
        OnPropertyChanged(nameof(TaggerAvailabilityHint));
    }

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

    private void SynchronizeTaggerOptions()
    {
        _isSynchronizingTaggerOptions = true;
        try
        {
            SelectedTaggerOption = TaggerStrategyOptions.FirstOrDefault(
                option => string.Equals(
                    option.Id,
                    Settings.SelectedTaggerId,
                    StringComparison.OrdinalIgnoreCase))
                ?? TaggerStrategyOptions[0];
        }
        finally
        {
            _isSynchronizingTaggerOptions = false;
        }

        OnPropertyChanged(nameof(TaggerAvailabilityHint));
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

    private async Task UpdateEngineAsync(CancellationToken cancellationToken)
    {
        IsEngineBusy = true;
        EngineProgress = 0;
        ClearEngineFeedback();

        var progress = new Progress<BinaryUpdateProgress>(value =>
        {
            EngineProgress = value.Percentage;
            EngineStatusMessage = value.StatusMessage;
        });

        try
        {
            var result = await _binaryManager.UpdateAsync(
                BinaryKind.YtDlp,
                progress,
                cancellationToken);

            if (result.WasCanceled)
            {
                EngineStatusMessage = result.Message;
                return;
            }

            if (!result.Succeeded)
            {
                EngineErrorMessage = result.Message;
                return;
            }

            IsEngineUpdateAvailable = false;
            LatestEngineVersion = result.Version;
            EngineProgress = 100;
            EngineStatusMessage =
                $"{result.Message} La próxima descarga usará la nueva versión.";

            await LoadEngineStatusesAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            EngineStatusMessage = "Actualización del motor cancelada.";
        }
        catch (Exception ex)
        {
            EngineErrorMessage = $"No se pudo actualizar el motor: {ex.Message}";
        }
        finally
        {
            IsEngineBusy = false;
        }
    }

    private async Task LoadEngineStatusesAsync(CancellationToken cancellationToken)
    {
        var statuses = await _binaryManager.GetStatusesAsync(cancellationToken);

        EngineStatuses = statuses
            .Select(CreateEngineStatusItem)
            .ToList();

        EngineStatusSummary = string.Join(
            " · ",
            statuses.Select(status =>
            {
                var name = GetShortName(status.Kind);
                if (!status.IsInstalled)
                {
                    return $"{name}: faltante";
                }

                return string.IsNullOrWhiteSpace(status.Version)
                    ? $"{name}: instalado"
                    : $"{name}: v{status.Version}";
            }));
    }

    private EngineStatusItem CreateEngineStatusItem(BinaryStatus status)
    {
        var actionLabel = status.Kind switch
        {
            BinaryKind.YtDlp when IsEngineUpdateAvailable &&
                                  !string.IsNullOrWhiteSpace(LatestEngineVersion) =>
                $"Actualizar a v{LatestEngineVersion}",
            BinaryKind.YtDlp when status.IsInstalled => "Actualizar",
            BinaryKind.YtDlp => "Instalar",
            _ => "Abrir descarga"
        };

        return new EngineStatusItem(
            status.Kind,
            status.DisplayName,
            status.IsInstalled,
            status.StateLabel,
            status.Version,
            status.FilePath,
            actionLabel,
            showAction: status.Kind == BinaryKind.YtDlp || !status.IsInstalled,
            RunBinaryActionCommand);
    }

    private static string BuildUpToDateMessage(BinaryUpdateCheckResult check)
    {
        if (!string.IsNullOrWhiteSpace(check.InstalledVersion))
        {
            return $"El motor ya está actualizado (v{check.InstalledVersion}).";
        }

        return string.IsNullOrWhiteSpace(check.LatestVersion)
            ? "No se pudo determinar la versión instalada del motor."
            : $"El motor no está instalado. Versión disponible: v{check.LatestVersion}.";
    }

    private static string GetShortName(BinaryKind kind) => kind switch
    {
        BinaryKind.YtDlp => "yt-dlp",
        BinaryKind.Ffmpeg => "ffmpeg",
        BinaryKind.Deno => "deno",
        _ => kind.ToString()
    };

    private void ClearEngineFeedback()
    {
        EngineStatusMessage = null;
        EngineErrorMessage = null;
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

/// <summary>Herramienta de etiquetado disponible.</summary>
public sealed record TaggerStrategyOption(
    string Id,
    string DisplayName,
    bool RequiresExecutable);

/// <summary>
/// Fila del diagnóstico del motor con su acción de actualización o descarga
/// asistida.
/// </summary>
public sealed class EngineStatusItem
{
    public EngineStatusItem(
        BinaryKind kind,
        string displayName,
        bool isInstalled,
        string stateLabel,
        string? version,
        string? filePath,
        string actionLabel,
        bool showAction,
        ICommand actionCommand)
    {
        Kind = kind;
        DisplayName = displayName;
        IsInstalled = isInstalled;
        StateLabel = stateLabel;
        Version = version;
        FilePath = filePath;
        ActionLabel = actionLabel;
        ShowAction = showAction;
        ActionCommand = actionCommand;
    }

    public BinaryKind Kind { get; }

    public string DisplayName { get; }

    public bool IsInstalled { get; }

    public bool IsMissing => !IsInstalled;

    public string StateLabel { get; }

    public string? Version { get; }

    public string? FilePath { get; }

    public string VersionLabel => !IsInstalled
        ? "No detectado"
        : string.IsNullOrWhiteSpace(Version)
            ? "Versión no detectada"
            : Version.StartsWith('v') ? Version : $"v{Version}";

    public string FilePathLabel => string.IsNullOrWhiteSpace(FilePath)
        ? "Sin ruta detectada"
        : FilePath;

    public string ActionLabel { get; }

    public bool ShowAction { get; }

    public ICommand ActionCommand { get; }
}
