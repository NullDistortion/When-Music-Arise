namespace WhenMusicArise.Domain.Enums;

/// <summary>
/// Formato de nombre para los archivos de audio terminados.
/// </summary>
public enum FileNamingFormat
{
    /// <summary>Estándar recomendado: "Artista - Canción.mp3".</summary>
    ArtistAndTrack = 0,

    /// <summary>
    /// Extendido condicional: "Artista - Canción - Álbum.mp3". Omite el álbum
    /// cuando el metadato no existe.
    /// </summary>
    ArtistTrackAndAlbum = 1,

    /// <summary>Minimalista: "Canción.mp3".</summary>
    TrackOnly = 2
}
