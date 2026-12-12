using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Infrastructure.Downloads;

/// <summary>
/// Convierte líneas de salida de <c>yt-dlp</c> en actualizaciones de progreso.
/// </summary>
public sealed partial class YtDlpProgressParser
{
    public bool TryParse(string line, [NotNullWhen(true)] out DownloadProgress? progress)
    {
        progress = null;

        if (string.IsNullOrWhiteSpace(line))
        {
            return false;
        }

        if (line.Contains("[ExtractAudio]", StringComparison.Ordinal) ||
            line.Contains("[ffmpeg]", StringComparison.Ordinal))
        {
            progress = new DownloadProgress(
                DownloadStage.Converting,
                100,
                "Procesando el audio…");
            return true;
        }

        var match = DownloadPercentageRegex().Match(line);
        if (!match.Success)
        {
            return false;
        }

        var percentage = double.Parse(
            match.Groups["percent"].Value,
            CultureInfo.InvariantCulture);

        progress = new DownloadProgress(
            DownloadStage.Downloading,
            Math.Clamp(percentage, 0, 100),
            FormattableString.Invariant($"Descargando audio… {percentage:0.0}%"));

        return true;
    }

    [GeneratedRegex(
        @"^\s*\[download\]\s+(?<percent>\d{1,3}(?:\.\d+)?)%",
        RegexOptions.CultureInvariant)]
    private static partial Regex DownloadPercentageRegex();
}
