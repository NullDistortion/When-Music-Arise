using System.Security.Cryptography;

namespace WhenMusicArise.Infrastructure.Binaries;

/// <summary>Resultado de verificar y promover un binario descargado.</summary>
public sealed record BinaryVerificationResult(
    bool Succeeded,
    string? Sha256,
    string? ErrorMessage)
{
    public static BinaryVerificationResult Success(string sha256) =>
        new(true, sha256, null);

    public static BinaryVerificationResult Failure(string message) =>
        new(false, null, message);
}

/// <summary>
/// Verifica el hash SHA-256 publicado por el release y solo entonces reemplaza
/// el ejecutable funcional. Un archivo alterado se elimina sin tocar el destino.
/// </summary>
public sealed class BinaryIntegrityVerifier
{
    private const int Sha256HexLength = 64;

    /// <summary>
    /// Extrae del archivo <c>SHA2-256SUMS</c> el hash del asset solicitado.
    /// Acepta el formato estándar <c>&lt;hash&gt;  &lt;nombre&gt;</c> y el
    /// prefijo <c>*</c> de modo binario.
    /// </summary>
    public static string? FindExpectedHash(string? checksumsContent, string assetName)
    {
        if (string.IsNullOrWhiteSpace(checksumsContent) ||
            string.IsNullOrWhiteSpace(assetName))
        {
            return null;
        }

        foreach (var rawLine in checksumsContent.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            var parts = line.Split(
                [' ', '\t'],
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (parts.Length < 2)
            {
                continue;
            }

            var candidateHash = parts[0];
            var candidateName = parts[1].TrimStart('*');
            var fileName = Path.GetFileName(candidateName);

            if (IsValidSha256(candidateHash) &&
                string.Equals(fileName, assetName, StringComparison.OrdinalIgnoreCase))
            {
                return candidateHash;
            }
        }

        return null;
    }

    /// <summary>
    /// Calcula el hash del temporal y, si coincide, lo mueve al destino de forma
    /// atómica y asigna permisos de ejecución en Unix. Si no coincide, elimina
    /// el temporal y deja intacto el binario anterior.
    /// </summary>
    public async Task<BinaryVerificationResult> VerifyAndPromoteAsync(
        string temporaryFilePath,
        string destinationFilePath,
        string expectedSha256,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(temporaryFilePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationFilePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(expectedSha256);

        if (!IsValidSha256(expectedSha256))
        {
            TryDeleteFile(temporaryFilePath);
            return BinaryVerificationResult.Failure(
                "El hash SHA-256 publicado por el release no tiene un formato válido.");
        }

        if (!File.Exists(temporaryFilePath))
        {
            return BinaryVerificationResult.Failure(
                "No se encontró el archivo temporal descargado para verificar.");
        }

        string actualSha256;
        try
        {
            actualSha256 = await ComputeSha256Async(temporaryFilePath, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            TryDeleteFile(temporaryFilePath);
            throw;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            TryDeleteFile(temporaryFilePath);
            return BinaryVerificationResult.Failure(
                $"No se pudo calcular el SHA-256 del archivo descargado: {ex.Message}");
        }

        if (!string.Equals(actualSha256, expectedSha256.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            TryDeleteFile(temporaryFilePath);
            return BinaryVerificationResult.Failure(
                "La verificación SHA-256 del binario descargado falló. " +
                $"Se esperaba {expectedSha256.Trim()} y se obtuvo {actualSha256}. " +
                "El archivo temporal se eliminó y el motor actual no se modificó.");
        }

        try
        {
            var destinationDirectory = Path.GetDirectoryName(destinationFilePath);
            if (!string.IsNullOrWhiteSpace(destinationDirectory))
            {
                Directory.CreateDirectory(destinationDirectory);
            }

            File.Move(temporaryFilePath, destinationFilePath, overwrite: true);

            if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
            {
                File.SetUnixFileMode(
                    destinationFilePath,
                    UnixFileMode.UserRead |
                    UnixFileMode.UserWrite |
                    UnixFileMode.UserExecute |
                    UnixFileMode.GroupRead |
                    UnixFileMode.GroupExecute |
                    UnixFileMode.OtherRead |
                    UnixFileMode.OtherExecute);
            }
        }
        catch (Exception ex) when (
            ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            TryDeleteFile(temporaryFilePath);
            return BinaryVerificationResult.Failure(
                $"No se pudo reemplazar el binario de forma atómica: {ex.Message}");
        }

        return BinaryVerificationResult.Success(actualSha256);
    }

    public static async Task<string> ComputeSha256Async(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        await using var stream = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920,
            useAsync: true);

        var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexStringLower(hash);
    }

    private static bool IsValidSha256(string? value)
    {
        if (value is null || value.Length != Sha256HexLength)
        {
            return false;
        }

        foreach (var character in value)
        {
            if (!char.IsAsciiHexDigit(character))
            {
                return false;
            }
        }

        return true;
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // La limpieza no debe ocultar el error de integridad.
        }
    }
}
