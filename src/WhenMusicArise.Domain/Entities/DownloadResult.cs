using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Domain.Entities;

/// <summary>
/// Resultado final de una operación de descarga.
/// </summary>
public sealed record DownloadResult(
    bool Succeeded,
    bool WasCanceled,
    string? OutputFilePath,
    string? ErrorMessage,
    DownloadFailureKind? FailureKind = null,
    string? ActionHint = null,
    bool RequiresAuthenticationSetup = false,
    IReadOnlyList<string>? OutputFilePaths = null)
{
    public static DownloadResult Success(string outputFilePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputFilePath);
        return new DownloadResult(
            true,
            false,
            outputFilePath,
            null,
            OutputFilePaths: [outputFilePath]);
    }

    public static DownloadResult Success(IReadOnlyList<string> outputFilePaths)
    {
        ArgumentNullException.ThrowIfNull(outputFilePaths);

        if (outputFilePaths.Count == 0)
        {
            throw new ArgumentException(
                "Debe existir al menos un archivo descargado.",
                nameof(outputFilePaths));
        }

        return new DownloadResult(
            true,
            false,
            outputFilePaths[0],
            null,
            OutputFilePaths: outputFilePaths);
    }

    public static DownloadResult Canceled() =>
        new(false, true, null, null);

    public static DownloadResult Failure(
        string errorMessage,
        DownloadFailureKind? failureKind = null,
        string? actionHint = null,
        bool requiresAuthenticationSetup = false) =>
        new(
            false,
            false,
            null,
            errorMessage,
            failureKind,
            actionHint,
            requiresAuthenticationSetup);

    public static DownloadResult Failure(DownloadError error)
    {
        ArgumentNullException.ThrowIfNull(error);

        return Failure(
            error.ToDiagnosticMessage(),
            error.Kind,
            error.ActionHint,
            error.RequiresAuthenticationSetup);
    }
}
