namespace WhenMusicArise.Domain.Enums;

/// <summary>
/// Etapa actual de una descarga.
/// </summary>
public enum DownloadStage
{
    Initializing,
    Downloading,
    Converting,
    Finalizing,
    Completed,
    Cancelled,
    Failed
}
