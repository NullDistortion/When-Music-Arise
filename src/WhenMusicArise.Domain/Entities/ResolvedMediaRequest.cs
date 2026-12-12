using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Domain.Entities;

/// <summary>
/// Resultado de resolver una URL de entrada mediante una estrategia de fuente:
/// contiene el destino final que recibirá <c>yt-dlp</c> y los selectores de
/// calidad/formato que corresponden a esa plataforma.
/// </summary>
public sealed record ResolvedMediaRequest(
    string PlatformName,
    string TargetUrl,
    AudioQualityTier QualityTier,
    AudioOutputFormat OutputFormat,
    string FormatSelector,
    string? AudioQuality = null,
    bool IsCollection = false,
    string? InformationNotice = null);
