using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Infrastructure.Sources;

internal enum SourceQualityProfile
{
    Default,
    SoundCloud,
    Bandcamp
}

/// <summary>
/// Traduce los niveles de calidad de la aplicación a selectores nativos de
/// <c>yt-dlp</c>. Cada plataforma expone códecs y bitrates distintos.
/// </summary>
internal static class YtDlpQualityProfiles
{
    public static string GetFormatSelector(
        SourceQualityProfile profile,
        AudioQualityTier quality) => (profile, quality) switch
    {
        (SourceQualityProfile.SoundCloud, AudioQualityTier.Maximum) => "bestaudio/best",
        (SourceQualityProfile.SoundCloud, AudioQualityTier.Balanced) =>
            "bestaudio[abr<=128]/bestaudio/best",
        (SourceQualityProfile.SoundCloud, AudioQualityTier.Lightweight) =>
            "worstaudio/worst",

        (SourceQualityProfile.Bandcamp, AudioQualityTier.Maximum) => "bestaudio/best",
        (SourceQualityProfile.Bandcamp, AudioQualityTier.Balanced) =>
            "bestaudio[abr<=192]/bestaudio/best",
        (SourceQualityProfile.Bandcamp, AudioQualityTier.Lightweight) =>
            "worstaudio/worst",

        (_, AudioQualityTier.Maximum) => "bestaudio/best",
        (_, AudioQualityTier.Balanced) => "bestaudio[abr<=192]/bestaudio/best",
        (_, AudioQualityTier.Lightweight) => "worstaudio/worst",
        _ => throw new ArgumentOutOfRangeException(
            nameof(quality),
            quality,
            "El nivel de calidad no es válido.")
    };

    public static string? GetAudioQuality(AudioOutputFormat format, AudioQualityTier quality)
    {
        if (format != AudioOutputFormat.Mp3)
        {
            return null;
        }

        return quality switch
        {
            AudioQualityTier.Maximum => "0",
            AudioQualityTier.Balanced => "5",
            AudioQualityTier.Lightweight => "9",
            _ => throw new ArgumentOutOfRangeException(
                nameof(quality),
                quality,
                "El nivel de calidad no es válido.")
        };
    }
}
