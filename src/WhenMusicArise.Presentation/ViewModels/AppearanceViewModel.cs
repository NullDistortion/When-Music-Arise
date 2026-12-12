using Avalonia;
using Avalonia.Media;
using AvaloniaFontFamily = Avalonia.Media.FontFamily;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using WhenMusicArise.Application.Settings;
using WhenMusicArise.Application.Theming;
using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;
using WhenMusicArise.Presentation.Messages;
using WhenMusicArise.Presentation.Services;

namespace WhenMusicArise.Presentation.ViewModels;

public sealed partial class AppearanceViewModel : ViewModelBase
{
    private static readonly ThemePresetOption CustomPresetOption =
        new(ThemeDefinition.CustomPresetName, IsCustom: true);

    private readonly IThemeRepository _themeRepository;
    private readonly IAppSettingsService _settingsService;
    private readonly ThemeApplicatorService _themeApplicator;

    private bool _isSynchronizing;
    private bool _isLoaded;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatusMessage))]
    private string? _statusMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasErrorMessage))]
    private string? _errorMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasThemeValidationError))]
    private string? _themeValidationMessage;

    [ObservableProperty]
    private string _windowBackgroundHex = "#282A36";

    [ObservableProperty]
    private string _surfaceBackgroundHex = "#44475A";

    [ObservableProperty]
    private string _primaryButtonHex = "#BD93F9";

    [ObservableProperty]
    private string _accentHex = "#FF79C6";

    [ObservableProperty]
    private string _primaryTextHex = "#F8F8F2";

    [ObservableProperty]
    private string _secondaryTextHex = "#B8B8C8";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewFontFamily))]
    private string _fontFamily = "Inter";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewCornerRadius))]
    private double _cornerRadius = 12;

    [ObservableProperty]
    private bool _enableGlassEffect;

    [ObservableProperty]
    private ThemePresetOption _selectedPresetOption;

    [ObservableProperty]
    private LayoutOption _selectedLayoutOption;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ContrastLabel))]
    private double _contrastRatio;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ContrastLabel))]
    private bool _hasContrastWarning;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewGreeting))]
    private string? _userDisplayName;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewGreetingVisible))]
    private bool _showWelcomeGreeting = true;

    [ObservableProperty]
    private IBrush _previewWindowBackground = Brushes.Transparent;

    [ObservableProperty]
    private IBrush _previewSurfaceBackground = Brushes.Transparent;

    [ObservableProperty]
    private IBrush _previewPrimaryButton = Brushes.Transparent;

    [ObservableProperty]
    private IBrush _previewPrimaryButtonText = Brushes.White;

    [ObservableProperty]
    private IBrush _previewAccent = Brushes.Transparent;

    [ObservableProperty]
    private IBrush _previewPrimaryText = Brushes.White;

    [ObservableProperty]
    private IBrush _previewSecondaryText = Brushes.LightGray;

    public AppearanceViewModel(
        IThemeRepository themeRepository,
        IAppSettingsService settingsService,
        ThemeApplicatorService themeApplicator)
    {
        _themeRepository = themeRepository
            ?? throw new ArgumentNullException(nameof(themeRepository));
        _settingsService = settingsService
            ?? throw new ArgumentNullException(nameof(settingsService));
        _themeApplicator = themeApplicator
            ?? throw new ArgumentNullException(nameof(themeApplicator));

        PresetOptions =
        [
            .. ThemePresetCatalog.All.Select(
                preset => new ThemePresetOption(preset.Name, IsCustom: false)),
            CustomPresetOption
        ];

        LayoutOptions =
        [
            new(
                AppLayoutMode.Standard,
                "Estándar",
                "Formulario vertical con tarjetas apiladas."),
            new(
                AppLayoutMode.BentoGrid,
                "Bento Grid",
                "Cuadrícula con bloques de distinto tamaño."),
            new(
                AppLayoutMode.CompactPlayer,
                "Reproductor compacto",
                "Barra compacta centrada en la URL y el progreso.")
        ];

        _selectedPresetOption = PresetOptions[0];
        _selectedLayoutOption = LayoutOptions[0];
    }

    public string Title => "Apariencia";

    public string Description =>
        "Elige un preset o personaliza cada token con vista previa inmediata. " +
        "La app avisa si el contraste no cumple WCAG AA.";

    public IReadOnlyList<ThemePresetOption> PresetOptions { get; }

    public IReadOnlyList<LayoutOption> LayoutOptions { get; }

    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    public bool HasErrorMessage => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool HasThemeValidationError => !string.IsNullOrWhiteSpace(ThemeValidationMessage);

    public CornerRadius PreviewCornerRadius => new(CornerRadius);

    public FontFamily PreviewFontFamily
    {
        get
        {
            try
            {
                return string.IsNullOrWhiteSpace(FontFamily)
                    ? AvaloniaFontFamily.Default
                    : new AvaloniaFontFamily(FontFamily);
            }
            catch (ArgumentException)
            {
                return AvaloniaFontFamily.Default;
            }
        }
    }

    public string PreviewGreeting => string.IsNullOrWhiteSpace(UserDisplayName)
        ? "Bienvenido"
        : $"Bienvenido, {UserDisplayName.Trim()}";

    public bool PreviewGreetingVisible => ShowWelcomeGreeting;

    public string ContrastLabel =>
        HasContrastWarning
            ? $"Contraste bajo: {ContrastRatio:0.0}:1. El texto puede ser difícil de leer."
            : $"Contraste texto/fondo: {ContrastRatio:0.0}:1 (WCAG AA ✓)";

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return;
        }

        if (_isLoaded)
        {
            return;
        }

        IsBusy = true;
        ClearFeedback();

        try
        {
            var theme = await _themeRepository.LoadAsync(cancellationToken);
            var settings = await _settingsService.LoadAsync(cancellationToken);

            _isSynchronizing = true;
            try
            {
                LoadThemeIntoFields(theme);
                UserDisplayName = settings.UserDisplayName;
                ShowWelcomeGreeting = settings.ShowWelcomeGreeting;
                SelectPreset(theme.PresetName);
            }
            finally
            {
                _isSynchronizing = false;
            }

            ApplyPreview(userEdit: false);
            _isLoaded = true;
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Carga de apariencia cancelada.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"No se pudo cargar la apariencia: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void AutoFixContrast()
    {
        try
        {
            if (!WcagContrastService.IsValidHexColor(WindowBackgroundHex))
            {
                ErrorMessage =
                    "El color de fondo no es válido. Corrígelo antes de ajustar el contraste.";
                return;
            }

            PrimaryTextHex = WcagContrastService.GetBestTextColorHex(WindowBackgroundHex);
            StatusMessage =
                $"Contraste corregido automáticamente a {ContrastRatio:0.0}:1. " +
                "Guarda la apariencia para conservar el cambio.";
        }
        catch (FormatException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    [RelayCommand]
    private void RestoreDefaultTheme()
    {
        _isSynchronizing = true;
        try
        {
            LoadThemeIntoFields(ThemePresetCatalog.CreateDefault());
            SelectPreset(ThemePresetCatalog.DefaultPresetName);
        }
        finally
        {
            _isSynchronizing = false;
        }

        ApplyPreview(userEdit: false);
        StatusMessage = "Tema predeterminado cargado. Guarda la apariencia para conservarlo.";
    }

    [RelayCommand]
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        if (!TryBuildTheme(out var theme, out var validationError))
        {
            ErrorMessage = validationError;
            return;
        }

        IsBusy = true;
        ClearFeedback();

        try
        {
            await _themeRepository.SaveAsync(theme, cancellationToken);

            var settings = await _settingsService.LoadAsync(cancellationToken);
            settings.UserDisplayName = string.IsNullOrWhiteSpace(UserDisplayName)
                ? null
                : UserDisplayName.Trim();
            settings.ShowWelcomeGreeting = ShowWelcomeGreeting;
            await _settingsService.SaveAsync(settings, cancellationToken);

            _themeApplicator.Apply(theme);
            UpdatePreview(theme);
            WeakReferenceMessenger.Default.Send(new ThemePreviewMessage(theme));
            WeakReferenceMessenger.Default.Send(new SettingsSavedMessage(settings));

            StatusMessage =
                "Apariencia guardada. El tema y el saludo ya están activos.";
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Guardado de apariencia cancelado.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"No se pudo guardar la apariencia: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnSelectedPresetOptionChanged(ThemePresetOption value)
    {
        if (_isSynchronizing || value is null || value.IsCustom)
        {
            return;
        }

        var preset = ThemePresetCatalog.Find(value.Name);
        if (preset is null)
        {
            return;
        }

        _isSynchronizing = true;
        try
        {
            LoadThemeIntoFields(preset.Theme);
        }
        finally
        {
            _isSynchronizing = false;
        }

        ApplyPreview(userEdit: false);
        StatusMessage = $"Preset «{value.Name}» aplicado en vista previa.";
    }

    partial void OnWindowBackgroundHexChanged(string value) => HandleThemeFieldChanged();

    partial void OnSurfaceBackgroundHexChanged(string value) => HandleThemeFieldChanged();

    partial void OnPrimaryButtonHexChanged(string value) => HandleThemeFieldChanged();

    partial void OnAccentHexChanged(string value) => HandleThemeFieldChanged();

    partial void OnPrimaryTextHexChanged(string value) => HandleThemeFieldChanged();

    partial void OnSecondaryTextHexChanged(string value) => HandleThemeFieldChanged();

    partial void OnFontFamilyChanged(string value) => HandleThemeFieldChanged();

    partial void OnCornerRadiusChanged(double value) => HandleThemeFieldChanged();

    partial void OnSelectedLayoutOptionChanged(LayoutOption value)
    {
        if (value is null)
        {
            return;
        }

        HandleThemeFieldChanged();
    }

    partial void OnEnableGlassEffectChanged(bool value) => HandleThemeFieldChanged();

    private void HandleThemeFieldChanged()
    {
        if (_isSynchronizing)
        {
            return;
        }

        ApplyPreview(userEdit: true);
    }

    private void ApplyPreview(bool userEdit)
    {
        if (!TryBuildTheme(out var theme, out var validationError))
        {
            ThemeValidationMessage = validationError;
            return;
        }

        ThemeValidationMessage = null;

        if (userEdit && !SelectedPresetOption.IsCustom)
        {
            _isSynchronizing = true;
            try
            {
                SelectedPresetOption = CustomPresetOption;
            }
            finally
            {
                _isSynchronizing = false;
            }

            theme.PresetName = ThemeDefinition.CustomPresetName;
        }

        _themeApplicator.Apply(theme);
        UpdatePreview(theme);
        UpdateContrast(theme);
        WeakReferenceMessenger.Default.Send(new ThemePreviewMessage(theme));
    }

    private void UpdatePreview(ThemeDefinition theme)
    {
        PreviewWindowBackground = CreateBrush(theme.WindowBackgroundHex);
        PreviewSurfaceBackground = CreateBrush(theme.SurfaceBackgroundHex);
        PreviewPrimaryButton = CreateBrush(theme.PrimaryButtonHex);
        PreviewPrimaryButtonText = CreateBrush(
            WcagContrastService.GetBestTextColorHex(theme.PrimaryButtonHex));
        PreviewAccent = CreateBrush(theme.AccentHex);
        PreviewPrimaryText = CreateBrush(theme.PrimaryTextHex);
        PreviewSecondaryText = CreateBrush(theme.SecondaryTextHex);
    }

    private void UpdateContrast(ThemeDefinition theme)
    {
        if (!WcagContrastService.TryCalculateContrastRatio(
                theme.PrimaryTextHex,
                theme.WindowBackgroundHex,
                out var ratio))
        {
            HasContrastWarning = false;
            ContrastRatio = 0;
            return;
        }

        ContrastRatio = ratio;
        HasContrastWarning = ratio < WcagContrastService.MinimumNormalTextRatio;
    }

    private bool TryBuildTheme(out ThemeDefinition theme, out string errorMessage)
    {
        theme = ThemePresetCatalog.CreateDefault();
        var colorFields = new (string Label, string Value)[]
        {
            ("fondo de ventana", WindowBackgroundHex),
            ("superficie", SurfaceBackgroundHex),
            ("botón principal", PrimaryButtonHex),
            ("acento", AccentHex),
            ("texto principal", PrimaryTextHex),
            ("texto secundario", SecondaryTextHex)
        };

        foreach (var (label, value) in colorFields)
        {
            if (!WcagContrastService.IsValidHexColor(value))
            {
                errorMessage =
                    $"El color de {label} no es un hexadecimal válido (#RRGGBB o #RGB).";
                return false;
            }
        }

        if (string.IsNullOrWhiteSpace(FontFamily))
        {
            errorMessage = "La familia tipográfica no puede estar vacía.";
            return false;
        }

        theme = ThemeNormalizer.Normalize(new ThemeDefinition
        {
            PresetName = SelectedPresetOption.IsCustom
                ? ThemeDefinition.CustomPresetName
                : SelectedPresetOption.Name,
            WindowBackgroundHex = WindowBackgroundHex,
            SurfaceBackgroundHex = SurfaceBackgroundHex,
            PrimaryButtonHex = PrimaryButtonHex,
            AccentHex = AccentHex,
            PrimaryTextHex = PrimaryTextHex,
            SecondaryTextHex = SecondaryTextHex,
            FontFamily = FontFamily,
            CornerRadius = CornerRadius,
            LayoutMode = SelectedLayoutOption.Value,
            EnableGlassEffect = EnableGlassEffect
        });

        errorMessage = string.Empty;
        return true;
    }

    private void LoadThemeIntoFields(ThemeDefinition theme)
    {
        WindowBackgroundHex = theme.WindowBackgroundHex;
        SurfaceBackgroundHex = theme.SurfaceBackgroundHex;
        PrimaryButtonHex = theme.PrimaryButtonHex;
        AccentHex = theme.AccentHex;
        PrimaryTextHex = theme.PrimaryTextHex;
        SecondaryTextHex = theme.SecondaryTextHex;
        FontFamily = theme.FontFamily;
        CornerRadius = theme.CornerRadius;
        EnableGlassEffect = theme.EnableGlassEffect;
        SelectedLayoutOption = LayoutOptions.FirstOrDefault(
            option => option.Value == theme.LayoutMode)
            ?? LayoutOptions[0];
    }

    private void SelectPreset(string presetName)
    {
        SelectedPresetOption = PresetOptions.FirstOrDefault(
            option => !option.IsCustom &&
                     string.Equals(option.Name, presetName, StringComparison.OrdinalIgnoreCase))
            ?? CustomPresetOption;
    }

    private void ClearFeedback()
    {
        StatusMessage = null;
        ErrorMessage = null;
        ThemeValidationMessage = null;
    }

    private static IBrush CreateBrush(string hex)
    {
        var color = HexColor.Parse(hex);
        return new SolidColorBrush(Color.FromRgb(color.Red, color.Green, color.Blue));
    }
}

/// <summary>Entrada del selector de presets.</summary>
public sealed record ThemePresetOption(string Name, bool IsCustom);

/// <summary>Entrada del selector de layouts.</summary>
public sealed record LayoutOption(
    AppLayoutMode Value,
    string Label,
    string Description);
