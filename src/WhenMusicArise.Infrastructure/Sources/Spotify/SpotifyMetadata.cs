namespace WhenMusicArise.Infrastructure.Sources.Spotify;

/// <summary>
/// Metadatos públicos mínimos obtenidos de una página o del endpoint oEmbed de
/// Spotify. Nunca se accede a contenido protegido por DRM.
/// </summary>
public sealed record SpotifyMetadata(string Title, string? Artist);
