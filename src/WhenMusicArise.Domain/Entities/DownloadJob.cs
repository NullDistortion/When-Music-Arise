using System.Collections.ObjectModel;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Domain.Entities;

/// <summary>
/// Unidad de trabajo que agrupa las pistas resueltas a partir de una URL.
/// </summary>
public sealed class DownloadJob
{
    public Guid JobId { get; init; } = Guid.NewGuid();

    public string InputUrl { get; set; } = string.Empty;

    public AudioQualityTier QualityTier { get; set; } = AudioQualityTier.Maximum;

    public AudioOutputFormat OutputFormat { get; set; } = AudioOutputFormat.Mp3;

    public bool AutoLaunchTagger { get; set; }

    public ObservableCollection<TrackItem> Tracks { get; } = new();
}
