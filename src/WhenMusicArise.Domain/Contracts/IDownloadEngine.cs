using WhenMusicArise.Domain.Entities;

namespace WhenMusicArise.Domain.Contracts;

/// <summary>
/// Motor de descarga y conversión de audio.
/// </summary>
public interface IDownloadEngine
{
    Task<DownloadResult> DownloadAsync(
        DownloadRequest request,
        IProgress<DownloadProgress>? progress = null,
        CancellationToken cancellationToken = default);
}
