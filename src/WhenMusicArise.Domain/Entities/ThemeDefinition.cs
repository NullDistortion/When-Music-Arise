using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Domain.Entities;

/// <summary>
/// Tokens semánticos del tema visual. Se persiste en <c>theme.json</c> dentro
/// de la carpeta de configuración activa.
/// </summary>
public sealed class ThemeDefinition
{
    public const string CustomPresetName = "Personalizado";

    public string PresetName { get; set; } = CustomPresetName;

    public string WindowBackgroundHex { get; set; } = "#1E1E2E";

    public string SurfaceBackgroundHex { get; set; } = "#2A2A3C";

    public string PrimaryButtonHex { get; set; } = "#7C5CFF";

    public string AccentHex { get; set; } = "#FF79C6";

    public string PrimaryTextHex { get; set; } = "#F8F8F2";

    public string SecondaryTextHex { get; set; } = "#B8B8C8";

    public string FontFamily { get; set; } = "Inter";

    public double CornerRadius { get; set; } = 12;

    public AppLayoutMode LayoutMode { get; set; } = AppLayoutMode.Standard;

    public bool EnableGlassEffect { get; set; }

    public ThemeDefinition Clone() => (ThemeDefinition)MemberwiseClone();
}
