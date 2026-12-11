namespace WhenMusicArise.Domain.Entities;

/// <summary>
/// Pista individual que forma parte de un trabajo de descarga.
/// </summary>
public sealed class TrackItem
{
    public string Id { get; init; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Artist { get; set; } = string.Empty;

    public string SourceUrl { get; set; } = string.Empty;

    public Enums.TrackStatus Status { get; set; } = Enums.TrackStatus.Queued;

    /// <summary>Progreso de la pista en el rango 0-100.</summary>
    public double Progress { get; set; }

    public string? ErrorReason { get; set; }

    public string? OutputFilePath { get; set; }
}
