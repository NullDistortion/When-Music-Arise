using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using WhenMusicArise.Application.Settings;
using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;
using WhenMusicArise.Presentation.Messages;
using WhenMusicArise.Presentation.Services;

namespace WhenMusicArise.Presentation.ViewModels;

public sealed partial class MainWindowViewModel : ViewModelBase,
    IRecipient<SettingsSavedMessage>,
    IRecipient<OpenSettingsMessage>,
    IRecipient<ThemePreviewMessage>
{
    private readonly IAppSettingsService _settingsService;
    private readonly IThemeRepository _themeRepository;
    private readonly ITaggerStrategyResolver _taggerResolver;
    private readonly ThemeApplicatorService _themeApplicator;
    private readonly IBinaryManager _binaryManager;

    private bool _initialized;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDownloadsActive))]
    [NotifyPropertyChangedFor(nameof(IsSettingsActive))]
    [NotifyPropertyChangedFor(nameof(IsAppearanceActive))]
    private ViewModelBase _currentViewModel;

    [ObservableProperty]
    private string _greeting = "Bienvenido";

    [ObservableProperty]
    private bool _isGreetingVisible = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotificationVisible))]
    private string? _notificationMessage;

    [ObservableProperty]
    private bool _isEngineUpdateActionVisible;

    [ObservableProperty]
    private string _engineUpdateActionLabel = "Actualizar ahora";

    [ObservableProperty]
    private bool _isUpdatingEngine;

    [ObservableProperty]
    private string _taggerActionLabel = "Etiquetar carpeta";

    public MainWindowViewModel(
        IAppSettingsService settingsService,
        IThemeRepository themeRepository,
        ITaggerStrategyResolver taggerResolver,
        ThemeApplicatorService themeApplicator,
        IBinaryManager binaryManager,
        DownloadsViewModel downloadsViewModel,
        SettingsViewModel settingsViewModel,
        AppearanceViewModel appearanceViewModel)
    {
        _settingsService = settingsService;
        _themeRepository = themeRepository;
        _taggerResolver = taggerResolver;
        _themeApplicator = themeApplicator;
        _binaryManager = binaryManager;

        Downloads = downloadsViewModel;
        Settings = settingsViewModel;
        Appearance = appearanceViewModel;

        _currentViewModel = downloadsViewModel;

        WeakReferenceMessenger.Default.RegisterAll(this);
    }

    public DownloadsViewModel Downloads { get; }

    public SettingsViewModel Settings { get; }

    public AppearanceViewModel Appearance { get; }

    public bool IsDownloadsActive => ReferenceEquals(CurrentViewModel, Downloads);

    public bool IsSettingsActive => ReferenceEquals(CurrentViewModel, Settings);

    public bool IsAppearanceActive => ReferenceEquals(CurrentViewModel, Appearance);

    public bool IsNotificationVisible => !string.IsNullOrWhiteSpace(NotificationMessage);

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;

        try
        {
            var theme = await _themeRepository.LoadAsync(cancellationToken);
            _themeApplicator.Apply(theme);
            Downloads.ApplyTheme(theme);

            var hasSavedSettings = await _settingsService.HasSavedSettingsAsync(cancellationToken);
            var settings = await _settingsService.LoadAsync(cancellationToken);
            ApplySettings(settings);

            if (!hasSavedSettings)
            {
                // Primer inicio: se abre Configuración para completar las rutas.
                await Settings.LoadAsync(cancellationToken);
                Settings.ShowInfo(
                    "Primer inicio: revisa la carpeta de descarga y pulsa «Guardar cambios» " +
                    "para completar la configuración.");
                CurrentViewModel = Settings;
            }
        }
        catch (Exception ex)
        {
            ShowNotification($"No se pudo cargar la configuración: {ex.Message}");
        }

        // La consulta a GitHub se ejecuta fuera del hilo de UI y nunca bloquea
        // el arranque; si falla, se reintentará en la siguiente apertura.
        _ = CheckEngineUpdateInBackgroundAsync();
    }

    [RelayCommand]
    private void ShowDownloads() => CurrentViewModel = Downloads;

    [RelayCommand]
    private async Task ShowSettingsAsync(CancellationToken cancellationToken)
    {
        await Settings.LoadAsync(cancellationToken);
        CurrentViewModel = Settings;
    }

    [RelayCommand]
    private async Task ShowAppearanceAsync(CancellationToken cancellationToken)
    {
        await Appearance.LoadAsync(cancellationToken);
        CurrentViewModel = Appearance;
    }

    [RelayCommand]
    private async Task UpdateEngineAsync(CancellationToken cancellationToken)
    {
        if (IsUpdatingEngine)
        {
            return;
        }

        IsUpdatingEngine = true;
        IsEngineUpdateActionVisible = false;

        var progress = new Progress<BinaryUpdateProgress>(value =>
        {
            NotificationMessage = value.StatusMessage;
        });

        try
        {
            var result = await _binaryManager.UpdateAsync(
                BinaryKind.YtDlp,
                progress,
                cancellationToken);

            if (result.WasCanceled)
            {
                ShowNotification(result.Message);
                return;
            }

            if (!result.Succeeded)
            {
                NotificationMessage = $"No se pudo actualizar el motor: {result.Message}";
                EngineUpdateActionLabel = "Reintentar actualización";
                IsEngineUpdateActionVisible = true;
                return;
            }

            ShowNotification(
                $"{result.Message} La próxima descarga usará la nueva versión.");
            await Settings.RefreshEngineStatusAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            ShowNotification("Actualización del motor cancelada.");
        }
        catch (Exception ex)
        {
            NotificationMessage = $"No se pudo actualizar el motor: {ex.Message}";
            EngineUpdateActionLabel = "Reintentar actualización";
            IsEngineUpdateActionVisible = true;
        }
        finally
        {
            IsUpdatingEngine = false;
        }
    }

    [RelayCommand]
    private async Task OpenTaggerAsync(CancellationToken cancellationToken)
    {
        try
        {
            var settings = await _settingsService.LoadAsync(cancellationToken);

            if (string.IsNullOrWhiteSpace(settings.DownloadDirectory))
            {
                await Settings.LoadAsync(cancellationToken);
                Settings.ShowInfo(
                    "Configura la carpeta de descarga antes de abrir el etiquetador.");
                CurrentViewModel = Settings;
                return;
            }

            var strategy = _taggerResolver.Resolve(
                settings.SelectedTaggerId,
                settings.TaggerExecutablePath);

            await strategy.LaunchAsync(
                settings.TaggerExecutablePath,
                settings.DownloadDirectory,
                [],
                cancellationToken);

            ShowNotification(
                string.Equals(
                    strategy.Id,
                    TaggerStrategyIds.BuiltIn,
                    StringComparison.OrdinalIgnoreCase)
                    ? "Etiquetado básico completado en la carpeta de descargas."
                    : $"Etiquetador «{strategy.DisplayName}» iniciado sobre la carpeta de descargas.");
        }
        catch (OperationCanceledException)
        {
            // El usuario canceló la operación; no se muestra error.
        }
        catch (Exception ex)
        {
            ShowNotification($"No se pudo abrir el etiquetador: {ex.Message}");
        }
    }

    [RelayCommand]
    private void DismissNotification()
    {
        NotificationMessage = null;
        IsEngineUpdateActionVisible = false;
    }

    private async Task CheckEngineUpdateInBackgroundAsync()
    {
        try
        {
            var check = await Task
                .Run(
                    () => _binaryManager.CheckForUpdatesAsync(force: false),
                    CancellationToken.None)
                .ConfigureAwait(false);

            if (!check.IsUpdateAvailable ||
                string.IsNullOrWhiteSpace(check.LatestVersion))
            {
                return;
            }

            Dispatcher.UIThread.Post(() => ShowEngineUpdateNotice(check));
        }
        catch (Exception)
        {
            // La comprobación es oportunista: un fallo de red no debe alterar
            // el arranque ni mostrar errores crudos al usuario.
        }
    }

    private void ShowEngineUpdateNotice(BinaryUpdateCheckResult check)
    {
        var version = $"v{check.LatestVersion}";
        NotificationMessage = check.IsInstalled
            ? $"Hay una nueva versión del motor de descarga disponible ({version}). " +
              "Si no actualizas, las descargas de YouTube pueden fallar con error 403. " +
              "¿Deseas actualizar ahora?"
            : $"El motor de descarga (yt-dlp) no está instalado. La versión disponible es {version}. " +
              "Sin él, las descargas de YouTube fallarán con error 403. " +
              "¿Deseas instalarlo ahora?";

        EngineUpdateActionLabel = check.IsInstalled ? "Actualizar ahora" : "Instalar ahora";
        IsEngineUpdateActionVisible = true;
    }

    public void Receive(SettingsSavedMessage message)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            ApplySettings(message.Settings);
        }
        else
        {
            Dispatcher.UIThread.Post(() => ApplySettings(message.Settings));
        }
    }

    public void Receive(OpenSettingsMessage message)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            _ = ShowSettingsAsync(CancellationToken.None);
        }
        else
        {
            Dispatcher.UIThread.Post(() => _ = ShowSettingsAsync(CancellationToken.None));
        }
    }

    public void Receive(ThemePreviewMessage message)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            Downloads.ApplyTheme(message.Theme);
        }
        else
        {
            Dispatcher.UIThread.Post(() => Downloads.ApplyTheme(message.Theme));
        }
    }

    private void ApplySettings(AppSettings settings)
    {
        ApplyGreeting(settings);
        ApplyTaggerActionLabel(settings);
        Downloads.ApplySettings(settings);
    }

    private void ApplyTaggerActionLabel(AppSettings settings)
    {
        var strategy = _taggerResolver.Resolve(
            settings.SelectedTaggerId,
            settings.TaggerExecutablePath);

        TaggerActionLabel = string.Equals(
            strategy.Id,
            TaggerStrategyIds.BuiltIn,
            StringComparison.OrdinalIgnoreCase)
            ? "Etiquetar carpeta"
            : "Abrir Etiquetador";
    }

    private void ApplyGreeting(AppSettings settings)
    {
        if (!settings.ShowWelcomeGreeting)
        {
            IsGreetingVisible = false;
            Greeting = string.Empty;
            return;
        }

        IsGreetingVisible = true;
        var displayName = settings.UserDisplayName?.Trim();
        Greeting = string.IsNullOrEmpty(displayName)
            ? "Bienvenido"
            : $"Bienvenido, {displayName}";
    }

    private void ShowNotification(string message)
    {
        IsEngineUpdateActionVisible = false;
        NotificationMessage = message;
    }
}
