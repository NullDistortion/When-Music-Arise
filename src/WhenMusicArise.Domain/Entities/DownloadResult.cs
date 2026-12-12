namespace WhenMusicArise.Domain.Entities;

/// <summary>
/// Resultado final de una operación de descarga.
/// </summary>
public sealed record DownloadResult(
    bool Succeeded,
    bool WasCanceled,
    string? OutputFilePath,
    string? ErrorMessage)
{
    public static DownloadResult Success(string outputFilePath) =>
        new(true, false, outputFilePath, null);

    public static DownloadResult Canceled() =>
        new(false, true, null, null);

    public static DownloadResult Failure(string errorMessage) =>
        new(false, false, null, errorMessage);
}
