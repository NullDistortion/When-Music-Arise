using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Infrastructure.Sources;

/// <summary>
/// SoundCloud: pistas individuales y sets/playlists. Ajusta los selectores de
/// calidad a los bitrates habituales de la plataforma.
/// </summary>
public sealed class SoundCloudSourceStrategy : IMediaSourceStrategy
{
    private static readonly string[] Domains =
    [
        "soundcloud.com",
        "on.soundcloud.com",
        "soundcloud.app.goo.gl"
    ];

    public string PlatformName => "SoundCloud";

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

        var isCollection = uri.AbsolutePath.Contains(
            "/sets/",
            StringComparison.OrdinalIgnoreCase);

        var resolved = new ResolvedMediaRequest(
            PlatformName,
            uri.AbsoluteUri,
            quality,
            format,
            YtDlpQualityProfiles.GetFormatSelector(SourceQualityProfile.SoundCloud, quality),
            YtDlpQualityProfiles.GetAudioQuality(format, quality),
            isCollection);

        return Task.FromResult(resolved);
    }
}
