using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Application.Theming;

/// <summary>
/// Normaliza un tema cargado o editado: valida colores hexadecimales, límites
/// del radio, fuente y layout, y sustituye valores inválidos por los del preset
/// de referencia.
/// </summary>
public static class ThemeNormalizer
{
    public const double MinimumCornerRadius = 0;

    public const double MaximumCornerRadius = 32;

    public static ThemeDefinition Normalize(ThemeDefinition? source)
    {
        if (source is null)
        {
            return ThemePresetCatalog.CreateDefault();
        }

        var normalized = source.Clone();
        var preset = ThemePresetCatalog.Find(normalized.PresetName);
        var reference = preset?.Theme ?? ThemePresetCatalog.CreateDefault();

        normalized.PresetName = preset?.Name ?? ThemeDefinition.CustomPresetName;
        normalized.WindowBackgroundHex = NormalizeHex(
            normalized.WindowBackgroundHex,
            reference.WindowBackgroundHex);
        normalized.SurfaceBackgroundHex = NormalizeHex(
            normalized.SurfaceBackgroundHex,
            reference.SurfaceBackgroundHex);
        normalized.PrimaryButtonHex = NormalizeHex(
            normalized.PrimaryButtonHex,
            reference.PrimaryButtonHex);
        normalized.AccentHex = NormalizeHex(normalized.AccentHex, reference.AccentHex);
        normalized.PrimaryTextHex = NormalizeHex(
            normalized.PrimaryTextHex,
            reference.PrimaryTextHex);
        normalized.SecondaryTextHex = NormalizeHex(
            normalized.SecondaryTextHex,
            reference.SecondaryTextHex);

        normalized.FontFamily = string.IsNullOrWhiteSpace(normalized.FontFamily)
            ? reference.FontFamily
            : normalized.FontFamily.Trim();

        if (!double.IsFinite(normalized.CornerRadius))
        {
            normalized.CornerRadius = reference.CornerRadius;
        }
        else
        {
            normalized.CornerRadius = Math.Clamp(
                normalized.CornerRadius,
                MinimumCornerRadius,
                MaximumCornerRadius);
        }

        if (!Enum.IsDefined(normalized.LayoutMode))
        {
            normalized.LayoutMode = reference.LayoutMode;
        }

        return normalized;
    }

    private static string NormalizeHex(string? value, string fallback) =>
        HexColor.TryParse(value, out var color)
            ? color.ToHex()
            : fallback;
}
