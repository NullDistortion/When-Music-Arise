using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Domain.Contracts;

/// <summary>
/// Gestiona los ejecutables externos: consulta releases de GitHub, descarga con
/// verificación SHA-256, promueve el binario de forma atómica y expone su estado.
/// </summary>
public interface IBinaryManager
{
    /// <summary>Carpeta de usuario donde se almacenan los binarios gestionados.</summary>
    string BinariesDirectory { get; }

    /// <summary>
    /// Ruta que debe ejecutar el motor. Devuelve el binario gestionado cuando
    /// existe y, en caso contrario, permite la resolución desde el <c>PATH</c>.
    /// </summary>
    string GetExecutablePath(BinaryKind kind);

    /// <summary>Diagnóstico de <c>yt-dlp</c>, <c>ffmpeg</c> y <c>deno</c>.</summary>
    Task<IReadOnlyList<BinaryStatus>> GetStatusesAsync(
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Consulta el último release. Respeta el intervalo mínimo salvo que
    /// <paramref name="force"/> sea <c>true</c> y usa el ETag guardado.
    /// </summary>
    Task<BinaryUpdateCheckResult> CheckForUpdatesAsync(
        bool force = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Descarga, verifica con SHA-256 y reemplaza el ejecutable indicado. Solo
    /// <see cref="BinaryKind.YtDlp"/> dispone de actualización automática.
    /// </summary>
    Task<BinaryUpdateResult> UpdateAsync(
        BinaryKind kind,
        IProgress<BinaryUpdateProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>Página oficial para la instalación asistida de un binario.</summary>
    Uri GetOfficialDownloadPage(BinaryKind kind);
}
