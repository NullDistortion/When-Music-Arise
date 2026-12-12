using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using WhenMusicArise.Application.Processes;
using WhenMusicArise.Application.Settings;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Presentation.Messages;

namespace WhenMusicArise.Presentation.ViewModels;

public sealed partial class MainWindowViewModel : ViewModelBase,
    IRecipient<SettingsSavedMessage>,
    IRecipient<OpenSettingsMessage>
{
    private readonly IAppSettingsService _settingsService;
    private readonly IExternalProcessLauncher _processLauncher;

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

    public MainWindowViewModel(
        IAppSettingsService settingsService,
        IExternalProcessLauncher processLauncher,
        DownloadsViewModel downloadsViewModel,
        SettingsViewModel settingsViewModel,
        AppearanceViewModel appearanceViewModel)
    {
        _settingsService = settingsService;
        _processLauncher = processLauncher;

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
    private void ShowAppearance() => CurrentViewModel = Appearance;

    [RelayCommand]
    private async Task OpenTaggerAsync(CancellationToken cancellationToken)
    {
        try
        {
            var settings = await _settingsService.LoadAsync(cancellationToken);

            if (string.IsNullOrWhiteSpace(settings.TaggerExecutablePath))
            {
                await Settings.LoadAsync(cancellationToken);
                Settings.ShowInfo("Configura la ruta del etiquetador para poder abrirlo.");
                CurrentViewModel = Settings;
                return;
            }

            await _processLauncher.LaunchAsync(
                settings.TaggerExecutablePath,
                cancellationToken: cancellationToken);

            ShowNotification("Etiquetador iniciado.");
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
    private void DismissNotification() => NotificationMessage = null;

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

    private void ApplySettings(AppSettings settings)
    {
        ApplyGreeting(settings);
        Downloads.ApplySettings(settings);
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
        NotificationMessage = message;
    }
}
