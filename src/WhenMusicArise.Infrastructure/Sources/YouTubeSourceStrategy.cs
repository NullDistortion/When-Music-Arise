using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Infrastructure.Sources;

/// <summary>
/// YouTube, YouTube Music y enlaces cortos de <c>youtu.be</c>. Detecta también
/// playlists para conservar la colección completa.
/// </summary>
public sealed class YouTubeSourceStrategy : IMediaSourceStrategy
{
    private static readonly string[] Domains =
    [
        "youtube.com",
        "youtu.be",
        "youtube-nocookie.com"
    ];

    public string PlatformName => "YouTube";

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

        var isCollection = IsPlaylist(uri);
        var resolved = new ResolvedMediaRequest(
            PlatformName,
            uri.AbsoluteUri,
            quality,
            format,
            YtDlpQualityProfiles.GetFormatSelector(SourceQualityProfile.Default, quality),
            YtDlpQualityProfiles.GetAudioQuality(format, quality),
            isCollection);

        return Task.FromResult(resolved);
    }

    private static bool IsPlaylist(Uri uri)
    {
        var path = uri.AbsolutePath;

        if (path.Contains("/playlist", StringComparison.OrdinalIgnoreCase) ||
            path.Contains("/browse", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // Un enlace de reproducción dentro de una playlist (watch?v=...&list=...)
        // se trata como vídeo individual para no descargar la lista completa.
        var hasVideo = MediaSourceHostMatcher.HasQueryParameter(uri, "v");
        var hasList = MediaSourceHostMatcher.HasQueryParameter(uri, "list");
        return hasList && !hasVideo;
    }
}
