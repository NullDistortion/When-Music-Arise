using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using WhenMusicArise.Application.Theming;
using WhenMusicArise.Domain.Entities;
using AvaloniaApplication = Avalonia.Application;

namespace WhenMusicArise.Presentation.Services;

/// <summary>
/// Aplica los tokens semánticos del tema en caliente sobre los recursos de la
/// aplicación, el tema Fluent y las ventanas abiertas. También gestiona la
/// transparencia Acrylic/Mica con respaldo sólido.
/// </summary>
public sealed class ThemeApplicatorService
{
    private readonly List<WeakReference<Window>> _windows = [];
    private ThemeDefinition _currentTheme = ThemePresetCatalog.CreateDefault();

    public ThemeDefinition CurrentTheme => _currentTheme.Clone();

    public void Apply(ThemeDefinition theme)
    {
        ArgumentNullException.ThrowIfNull(theme);

        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => Apply(theme));
            return;
        }

        var normalized = ThemeNormalizer.Normalize(theme);
        _currentTheme = normalized;

        if (AvaloniaApplication.Current is { } application)
        {
            ApplyResources(application, normalized);
            application.RequestedThemeVariant =
                IsDarkBackground(normalized.WindowBackgroundHex)
                    ? ThemeVariant.Dark
                    : ThemeVariant.Light;
        }

        foreach (var window in GetLiveWindows())
        {
            ApplyWindow(window, normalized);
        }
    }

    /// <summary>Vincula una ventana para actualizar su transparencia y fondo.</summary>
    public void AttachWindow(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        _windows.Add(new WeakReference<Window>(window));
        window.PropertyChanged += OnWindowPropertyChanged;
        ApplyWindow(window, _currentTheme);
    }

    private static void ApplyResources(AvaloniaApplication application, ThemeDefinition theme)
    {
        var resources = application.Resources;

        resources["WmaWindowBackgroundBrush"] = CreateBrush(theme.WindowBackgroundHex);
        resources["WmaSurfaceBackgroundBrush"] = CreateBrush(theme.SurfaceBackgroundHex);
        resources["WmaPrimaryButtonBrush"] = CreateBrush(theme.PrimaryButtonHex);
        resources["WmaPrimaryButtonTextBrush"] = CreateBrush(
            WcagContrastService.GetBestTextColorHex(theme.PrimaryButtonHex));
        resources["WmaAccentBrush"] = CreateBrush(theme.AccentHex);
        resources["WmaPrimaryTextBrush"] = CreateBrush(theme.PrimaryTextHex);
        resources["WmaSecondaryTextBrush"] = CreateBrush(theme.SecondaryTextHex);
        resources["WmaWindowBackgroundColor"] = ParseColor(theme.WindowBackgroundHex);
        resources["WmaCornerRadius"] = new CornerRadius(theme.CornerRadius);

        try
        {
            resources["WmaFontFamily"] = new FontFamily(theme.FontFamily);
        }
        catch (ArgumentException)
        {
            resources["WmaFontFamily"] = new FontFamily("Inter");
        }
    }

    private void ApplyWindow(Window window, ThemeDefinition theme)
    {
        window.FontFamily = (FontFamily?)AvaloniaApplication.Current?.Resources["WmaFontFamily"]
            ?? FontFamily.Default;

        if (theme.EnableGlassEffect)
        {
            window.TransparencyLevelHint =
            [
                WindowTransparencyLevel.AcrylicBlur,
                WindowTransparencyLevel.Mica,
                WindowTransparencyLevel.None
            ];
        }
        else
        {
            window.TransparencyLevelHint = [WindowTransparencyLevel.None];
        }

        UpdateWindowBackground(window, theme);
    }

    private void OnWindowPropertyChanged(
        object? sender,
        AvaloniaPropertyChangedEventArgs args)
    {
        if (sender is Window window &&
            args.Property == TopLevel.ActualTransparencyLevelProperty)
        {
            UpdateWindowBackground(window, _currentTheme);
        }
    }

    private static void UpdateWindowBackground(Window window, ThemeDefinition theme)
    {
        if (theme.EnableGlassEffect &&
            window.ActualTransparencyLevel != WindowTransparencyLevel.None)
        {
            window.Background = Brushes.Transparent;
            return;
        }

        window.Background = CreateBrush(theme.WindowBackgroundHex);
    }

    private IEnumerable<Window> GetLiveWindows()
    {
        for (var index = _windows.Count - 1; index >= 0; index--)
        {
            if (_windows[index].TryGetTarget(out var window))
            {
                yield return window;
            }
            else
            {
                _windows.RemoveAt(index);
            }
        }
    }

    private static SolidColorBrush CreateBrush(string hex) =>
        new(ParseColor(hex));

    private static Color ParseColor(string hex)
    {
        var color = HexColor.Parse(hex);
        return Color.FromRgb(color.Red, color.Green, color.Blue);
    }

    private static bool IsDarkBackground(string backgroundHex)
    {
        var color = HexColor.Parse(backgroundHex);
        return color.RelativeLuminance < 0.45;
    }
}
