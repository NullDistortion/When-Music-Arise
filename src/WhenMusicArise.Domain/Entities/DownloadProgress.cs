using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Domain.Entities;

/// <summary>
/// Progreso emitido por el motor de descarga durante la ejecución.
/// </summary>
public sealed record DownloadProgress(
    DownloadStage Stage,
    double Percentage,
    string StatusMessage,
    string? OutputFilePath = null);
