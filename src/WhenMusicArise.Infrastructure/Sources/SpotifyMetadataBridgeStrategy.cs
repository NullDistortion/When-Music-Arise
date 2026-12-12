using System.Text.RegularExpressions;
using WhenMusicArise.Domain;
using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;
using WhenMusicArise.Infrastructure.Sources.Spotify;

namespace WhenMusicArise.Infrastructure.Sources;

/// <summary>
/// Puente de metadatos de Spotify: obtiene artista y título públicos y
/// construye una búsqueda equivalente en YouTube Music. Nunca descarga audio de
/// Spotify ni intenta eludir su DRM.
/// </summary>
public sealed partial class SpotifyMetadataBridgeStrategy : IMediaSourceStrategy
{
    private readonly ISpotifyMetadataProvider _metadataProvider;

    public SpotifyMetadataBridgeStrategy(ISpotifyMetadataProvider metadataProvider)
    {
        _metadataProvider = metadataProvider
            ?? throw new ArgumentNullException(nameof(metadataProvider));
    }

    public string PlatformName => "Spotify";

    public bool CanHandle(Uri uri) =>
        MediaSourceHostMatcher.IsHttp(uri) &&
        MediaSourceHostMatcher.HostMatches(
            uri,
            "open.spotify.com",
            "spotify.com",
            "play.spotify.com");

    public async Task<ResolvedMediaRequest> ResolveAsync(
        Uri uri,
        AudioQualityTier quality,
        AudioOutputFormat format,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(uri);
        cancellationToken.ThrowIfCancellationRequested();

        var contentKind = ResolveContentKind(uri)
            ?? throw new MediaSourceResolutionException(
                "El enlace de Spotify no apunta a una pista, álbum o playlist compatible.");

        var metadata = await _metadataProvider
            .GetMetadataAsync(uri, cancellationToken)
            .ConfigureAwait(false);

        if (metadata is null || string.IsNullOrWhiteSpace(metadata.Title))
        {
            throw new MediaSourceResolutionException(
                "No se pudieron leer los metadatos públicos de Spotify. Comprueba que el " +
                "enlace sea de una pista, álbum o playlist pública, o pega el título en la " +
                "búsqueda de YouTube.");
        }

        var query = BuildSearchQuery(contentKind, metadata);
        var notice = contentKind switch
        {
            SpotifyContentKind.Track =>
                $"Spotify se resuelve buscando «{query}» en YouTube Music (no se descarga " +
                "audio de Spotify).",
            SpotifyContentKind.Album =>
                $"El álbum de Spotify se buscará como «{query}» en YouTube Music.",
            _ =>
                $"La playlist de Spotify se buscará como «{query}» en YouTube Music; revisa " +
                "que los resultados coincidan."
        };

        return new ResolvedMediaRequest(
            PlatformName,
            $"ytsearch1:{query}",
            quality,
            format,
            YtDlpQualityProfiles.GetFormatSelector(SourceQualityProfile.Default, quality),
            YtDlpQualityProfiles.GetAudioQuality(format, quality),
            IsCollection: contentKind != SpotifyContentKind.Track,
            InformationNotice: notice);
    }

    private static string BuildSearchQuery(
        SpotifyContentKind contentKind,
        SpotifyMetadata metadata)
    {
        var title = NormalizeWhitespace(metadata.Title);
        var artist = string.IsNullOrWhiteSpace(metadata.Artist)
            ? null
            : NormalizeWhitespace(metadata.Artist);

        var query = contentKind == SpotifyContentKind.Playlist || artist is null
            ? title
            : $"{artist} - {title}";

        // Una búsqueda excesivamente larga suele fallar; yt-dlp solo necesita
        // el comienzo significativo.
        return query.Length <= 180 ? query : query[..180].TrimEnd();
    }

    private static string NormalizeWhitespace(string value) =>
        WhitespaceRegex().Replace(value, " ").Trim();

    private static SpotifyContentKind? ResolveContentKind(Uri uri)
    {
        var segments = uri.AbsolutePath.Split(
            '/',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        for (var index = 0; index < segments.Length; index++)
        {
            if (index + 1 >= segments.Length)
            {
                break;
            }

            var kind = segments[index];
            if (string.Equals(kind, "track", StringComparison.OrdinalIgnoreCase))
            {
                return SpotifyContentKind.Track;
            }

            if (string.Equals(kind, "album", StringComparison.OrdinalIgnoreCase))
            {
                return SpotifyContentKind.Album;
            }

            if (string.Equals(kind, "playlist", StringComparison.OrdinalIgnoreCase))
            {
                return SpotifyContentKind.Playlist;
            }
        }

        return null;
    }

    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex WhitespaceRegex();

    private enum SpotifyContentKind
    {
        Track,
        Album,
        Playlist
    }
}
