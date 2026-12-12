using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Infrastructure.Sources;

/// <summary>
/// Bandcamp, Archive.org y Jamendo utilizan extractores nativos de
/// <c>yt-dlp</c>. No requieren autenticación ni transformaciones adicionales.
/// </summary>
public sealed class BandcampAndFreeAudioStrategy : IMediaSourceStrategy
{
    private static readonly string[] Domains =
    [
        "bandcamp.com",
        "archive.org",
        "jamendo.com"
    ];

    public string PlatformName => "Bandcamp y audio libre";

    public bool CanHandle(Uri uri) =>
        MediaSourceHostMatcher.IsHttp(uri) &&
        MediaSourceHostMatcher.HostMatches(uri, Domains);

    public Task<ResolvedMediaRequest> ResolveAsync(
        Uri uri,
        AudioQualityTier quality,
        AudioOutputFormat format,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(uri);
        cancellationToken.ThrowIfCancellationRequested();

        var isCollection =
            uri.AbsolutePath.Contains("/album/", StringComparison.OrdinalIgnoreCase) ||
            (MediaSourceHostMatcher.HostMatches(uri, "archive.org") &&
             uri.AbsolutePath.Contains("/details/", StringComparison.OrdinalIgnoreCase));

        var resolved = new ResolvedMediaRequest(
            PlatformName,
            uri.AbsoluteUri,
            quality,
            format,
            YtDlpQualityProfiles.GetFormatSelector(SourceQualityProfile.Bandcamp, quality),
            YtDlpQualityProfiles.GetAudioQuality(format, quality),
            isCollection);

        return Task.FromResult(resolved);
    }
}
