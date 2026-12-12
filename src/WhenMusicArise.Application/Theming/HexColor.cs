using System.Globalization;

namespace WhenMusicArise.Application.Theming;

/// <summary>
/// Color RGB independiente de la UI. Se usa para validar los tokens del tema y
/// calcular contraste sin acoplar la lógica a Avalonia.
/// </summary>
public readonly record struct HexColor(byte Red, byte Green, byte Blue)
{
    public static bool TryParse(string? value, out HexColor color)
    {
        color = default;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var hex = value.Trim();
        if (hex.StartsWith('#'))
        {
            hex = hex[1..];
        }

        if (hex.Length == 3)
        {
            hex = string.Concat(hex[0], hex[0], hex[1], hex[1], hex[2], hex[2]);
        }

        if (hex.Length != 6 ||
            !byte.TryParse(hex[..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var red) ||
            !byte.TryParse(hex[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var green) ||
            !byte.TryParse(hex[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var blue))
        {
            return false;
        }

        color = new HexColor(red, green, blue);
        return true;
    }

    public static HexColor Parse(string value)
    {
        if (!TryParse(value, out var color))
        {
            throw new FormatException($"El color «{value}» no es un valor hexadecimal válido.");
        }

        return color;
    }

    public string ToHex() => $"#{Red:X2}{Green:X2}{Blue:X2}";

    /// <summary>Luminancia relativa según WCAG 2.1.</summary>
    public double RelativeLuminance =>
        0.2126 * Linearize(Red) + 0.7152 * Linearize(Green) + 0.0722 * Linearize(Blue);

    private static double Linearize(byte channel)
    {
        var value = channel / 255d;
        return value <= 0.03928
            ? value / 12.92
            : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
