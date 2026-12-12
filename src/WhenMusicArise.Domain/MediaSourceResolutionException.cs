namespace WhenMusicArise.Domain;

/// <summary>
/// La URL no pertenece a ninguna fuente compatible o no se pudieron obtener
/// sus metadatos públicos.
/// </summary>
public sealed class MediaSourceResolutionException : Exception
{
    public MediaSourceResolutionException(string message)
        : base(message)
    {
    }

    public MediaSourceResolutionException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
