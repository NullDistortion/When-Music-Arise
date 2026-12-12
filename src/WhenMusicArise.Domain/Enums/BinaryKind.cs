namespace WhenMusicArise.Domain.Enums;

/// <summary>
/// Ejecutables externos cuyo ciclo de vida gestiona la aplicación.
/// </summary>
public enum BinaryKind
{
    /// <summary>Motor de descarga y extracción de metadatos.</summary>
    YtDlp,

    /// <summary>Conversor de audio necesario para generar MP3.</summary>
    Ffmpeg,

    /// <summary>Runtime JavaScript requerido por algunos extractores de YouTube.</summary>
    Deno
}
