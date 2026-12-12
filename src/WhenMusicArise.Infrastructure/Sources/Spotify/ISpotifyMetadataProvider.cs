namespace WhenMusicArise.Infrastructure.Sources.Spotify;

/// <summary>
/// Obtiene los metadatos públicos de Spotify. Se abstrae para poder simular
/// respuestas en las pruebas y para desacoplar la estrategia de la red.
/// </summary>
public interface ISpotifyMetadataProvider
{
    Task<SpotifyMetadata?> GetMetadataAsync(
        Uri uri,
        CancellationToken cancellationToken = default);
}
