using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Domain.Contracts;

/// <summary>
/// Selecciona la estrategia de fuente adecuada y resuelve la solicitud de
/// descarga final.
/// </summary>
public interface IMediaSourceResolver
{
    /// <summary>Devuelve la estrategia que reconoce la URL o <c>null</c>.</summary>
    IMediaSourceStrategy? TryResolve(Uri uri);

    Task<ResolvedMediaRequest> ResolveAsync(
        Uri uri,
        AudioQualityTier quality,
        AudioOutputFormat format,
        CancellationToken cancellationToken = default);
}
