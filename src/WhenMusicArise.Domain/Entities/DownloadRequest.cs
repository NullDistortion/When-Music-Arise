using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Domain.Entities;

/// <summary>
/// Solicitud de descarga de una pista individual o de una URL compatible con
/// <c>yt-dlp</c>.
/// </summary>
public sealed record DownloadRequest(
    string Url,
    string OutputDirectory,
    FileNamingFormat NamingFormat = FileNamingFormat.ArtistAndTrack,
    string? CookiesFilePath = null,
    AudioQualityTier QualityTier = AudioQualityTier.Maximum,
    AudioOutputFormat OutputFormat = AudioOutputFormat.Mp3,
    PreferredAuthMode AuthMode = PreferredAuthMode.Anonymous,
    string? BrowserForCookies = null);
