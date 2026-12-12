using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Infrastructure.Sources;

/// <summary>
/// Último recurso: cualquier URL HTTP(S) que <c>yt-dlp</c> sepa extraer.
/// Siempre se evalúa después de las estrategias específicas.
/// </summary>
public sealed class FallbackGenericStrategy : IMediaSourceStrategy
{
    public string PlatformName => "Genérico";

    public bool CanHandle(Uri uri) => MediaSourceHostMatcher.IsHttp(uri);

    public Task<ResolvedMediaRequest> ResolveAsync(
        Uri uri,
        AudioQualityTier quality,
        AudioOutputFormat format,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(uri);
        cancellationToken.ThrowIfCancellationRequested();

        var resolved = new ResolvedMediaRequest(
            PlatformName,
            uri.AbsoluteUri,
            quality,
            format,
            YtDlpQualityProfiles.GetFormatSelector(SourceQualityProfile.Default, quality),
            YtDlpQualityProfiles.GetAudioQuality(format, quality));

        return Task.FromResult(resolved);
    }
}
