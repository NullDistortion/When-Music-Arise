using WhenMusicArise.Domain;
using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Infrastructure.Sources;

/// <summary>
/// Selecciona la estrategia específica y deja el fallback genérico como último
/// recurso, sin importar el orden de registro en el contenedor.
/// </summary>
public sealed class MediaSourceResolver : IMediaSourceResolver
{
    private readonly IReadOnlyList<IMediaSourceStrategy> _strategies;

    public MediaSourceResolver(IEnumerable<IMediaSourceStrategy> strategies)
    {
        ArgumentNullException.ThrowIfNull(strategies);

        _strategies = strategies
            .OrderBy(strategy => strategy is FallbackGenericStrategy ? 1 : 0)
            .ToArray();

        if (_strategies.Count == 0)
        {
            throw new ArgumentException(
                "Debe registrarse al menos una estrategia de fuente.",
                nameof(strategies));
        }
    }

    public IMediaSourceStrategy? TryResolve(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        return _strategies.FirstOrDefault(strategy => strategy.CanHandle(uri));
    }

    public Task<ResolvedMediaRequest> ResolveAsync(
        Uri uri,
        AudioQualityTier quality,
        AudioOutputFormat format,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(uri);

        var strategy = TryResolve(uri)
            ?? throw new MediaSourceResolutionException(
                "La URL no pertenece a ninguna fuente compatible. Usa un enlace HTTP(S) de " +
                "YouTube, SoundCloud, Bandcamp, Archive.org, Jamendo o Spotify.");

        return strategy.ResolveAsync(uri, quality, format, cancellationToken);
    }
}
