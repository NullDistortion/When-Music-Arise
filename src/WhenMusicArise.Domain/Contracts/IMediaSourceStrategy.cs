using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Domain.Contracts;

/// <summary>
/// Estrategia de resolución para una plataforma de audio compatible con
/// <c>yt-dlp</c>.
/// </summary>
public interface IMediaSourceStrategy
{
    /// <summary>Nombre legible de la plataforma, tal como se muestra en la UI.</summary>
    string PlatformName { get; }

    /// <summary>Indica si la estrategia reconoce la URL indicada.</summary>
    bool CanHandle(Uri uri);

    /// <summary>
    /// Convierte la URL original en una solicitud resuelta con destino final y
    /// selectores de calidad propios de la plataforma.
    /// </summary>
    Task<ResolvedMediaRequest> ResolveAsync(
        Uri uri,
        AudioQualityTier quality,
        AudioOutputFormat format,
        CancellationToken cancellationToken = default);
}
