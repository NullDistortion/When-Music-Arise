namespace WhenMusicArise.Application.Theming;

/// <summary>
/// Cálculo del contraste WCAG 2.1 y elección automática del color de texto
/// legible para fondos y botones personalizados.
/// </summary>
public static class WcagContrastService
{
    public const double MinimumNormalTextRatio = 4.5;

    public const double MinimumLargeTextRatio = 3.0;

    public static bool IsValidHexColor(string? value) => HexColor.TryParse(value, out _);

    public static double CalculateContrastRatio(string foregroundHex, string backgroundHex)
    {
        var foreground = HexColor.Parse(foregroundHex);
        var background = HexColor.Parse(backgroundHex);
        var lighter = Math.Max(foreground.RelativeLuminance, background.RelativeLuminance);
        var darker = Math.Min(foreground.RelativeLuminance, background.RelativeLuminance);

        return (lighter + 0.05) / (darker + 0.05);
    }

    public static bool TryCalculateContrastRatio(
        string? foregroundHex,
        string? backgroundHex,
        out double ratio)
    {
        if (!HexColor.TryParse(foregroundHex, out _) ||
            !HexColor.TryParse(backgroundHex, out _))
        {
            ratio = 0;
            return false;
        }

        ratio = CalculateContrastRatio(foregroundHex!, backgroundHex!);
        return true;
    }

    public static bool MeetsWcagAa(string foregroundHex, string backgroundHex) =>
        CalculateContrastRatio(foregroundHex, backgroundHex) >= MinimumNormalTextRatio;

    public static bool MeetsWcagAaLargeText(string foregroundHex, string backgroundHex) =>
        CalculateContrastRatio(foregroundHex, backgroundHex) >= MinimumLargeTextRatio;

    /// <summary>
    /// Devuelve blanco o negro, el que ofrezca mayor contraste sobre el fondo.
    /// Con negro o blanco puro el ratio siempre es al menos 4.58:1 para
    /// cualquier color de fondo, por lo que la corrección automática cumple AA.
    /// </summary>
    public static string GetBestTextColorHex(string backgroundHex)
    {
        var background = HexColor.Parse(backgroundHex);
        var backgroundLuminance = background.RelativeLuminance;

        var contrastWithWhite = 1.05 / (backgroundLuminance + 0.05);
        var contrastWithBlack = (backgroundLuminance + 0.05) / 0.05;

        return contrastWithWhite >= contrastWithBlack ? "#FFFFFF" : "#000000";
    }

    /// <summary>
    /// Devuelve el texto actual si ya cumple AA o el color blanco/negro más
    /// legible en caso contrario.
    /// </summary>
    public static string EnsureAccessibleTextColor(string primaryTextHex, string backgroundHex) =>
        MeetsWcagAa(primaryTextHex, backgroundHex)
            ? HexColor.Parse(primaryTextHex).ToHex()
            : GetBestTextColorHex(backgroundHex);
}
