using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Application.Theming;

/// <summary>Preset de tema mostrado en la vista de Apariencia.</summary>
public sealed record ThemePreset(string Name, ThemeDefinition Theme);

/// <summary>
/// Catálogo de presets incluidos. Cada preset se materializa como una copia
/// independiente para que editarlo no altere el catálogo en memoria.
/// </summary>
public static class ThemePresetCatalog
{
    public const string DefaultPresetName = "Oscuro (Dracula)";

    public static IReadOnlyList<ThemePreset> All { get; } =
    [
        new(
            "Claro",
            new ThemeDefinition
            {
                PresetName = "Claro",
                WindowBackgroundHex = "#F4F6FB",
                SurfaceBackgroundHex = "#FFFFFF",
                PrimaryButtonHex = "#2563EB",
                AccentHex = "#7C3AED",
                PrimaryTextHex = "#18202B",
                SecondaryTextHex = "#556070",
                FontFamily = "Inter",
                CornerRadius = 12
            }),
        new(
            DefaultPresetName,
            new ThemeDefinition
            {
                PresetName = DefaultPresetName,
                WindowBackgroundHex = "#282A36",
                SurfaceBackgroundHex = "#44475A",
                PrimaryButtonHex = "#BD93F9",
                AccentHex = "#FF79C6",
                PrimaryTextHex = "#F8F8F2",
                SecondaryTextHex = "#B8B8C8",
                FontFamily = "Inter",
                CornerRadius = 12
            }),
        new(
            "Punk",
            new ThemeDefinition
            {
                PresetName = "Punk",
                WindowBackgroundHex = "#0B0B0D",
                SurfaceBackgroundHex = "#17171C",
                PrimaryButtonHex = "#FF2E88",
                AccentHex = "#C6FF00",
                PrimaryTextHex = "#F5F5F0",
                SecondaryTextHex = "#A8A8B3",
                FontFamily = "Consolas",
                CornerRadius = 0,
                LayoutMode = AppLayoutMode.BentoGrid
            }),
        new(
            "Tecno",
            new ThemeDefinition
            {
                PresetName = "Tecno",
                WindowBackgroundHex = "#070B24",
                SurfaceBackgroundHex = "#101838",
                PrimaryButtonHex = "#00E5FF",
                AccentHex = "#FF3DF2",
                PrimaryTextHex = "#EAF6FF",
                SecondaryTextHex = "#93A9C9",
                FontFamily = "Inter",
                CornerRadius = 8,
                LayoutMode = AppLayoutMode.CompactPlayer,
                EnableGlassEffect = true
            }),
        new(
            "Kawaii",
            new ThemeDefinition
            {
                PresetName = "Kawaii",
                WindowBackgroundHex = "#FFF4F9",
                SurfaceBackgroundHex = "#FFE6F2",
                PrimaryButtonHex = "#FF6FA5",
                AccentHex = "#A78BFA",
                PrimaryTextHex = "#5A2946",
                SecondaryTextHex = "#8A5B72",
                FontFamily = "Inter",
                CornerRadius = 20,
                LayoutMode = AppLayoutMode.BentoGrid
            })
    ];

    public static ThemeDefinition CreateDefault() =>
        Find(DefaultPresetName)!.Theme.Clone();

    public static ThemePreset? Find(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var trimmed = name.Trim();
        return All.FirstOrDefault(
            preset => string.Equals(preset.Name, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    public static ThemeDefinition CreateCopy(string presetName) =>
        Find(presetName)?.Theme.Clone() ?? CreateDefault();
}
