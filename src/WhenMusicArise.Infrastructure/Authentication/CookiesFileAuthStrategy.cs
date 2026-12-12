using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Infrastructure.Authentication;

/// <summary>
/// Autenticación mediante un archivo <c>cookies.txt</c> exportado por el
/// usuario.
/// </summary>
public sealed class CookiesFileAuthStrategy : IAuthStrategy
{
    private readonly string? _cookiesFilePath;

    public CookiesFileAuthStrategy(string? cookiesFilePath)
    {
        _cookiesFilePath = string.IsNullOrWhiteSpace(cookiesFilePath)
            ? null
            : cookiesFilePath.Trim();
    }

    public PreferredAuthMode Mode => PreferredAuthMode.CookiesFile;

    public IReadOnlyList<string> BuildArguments() =>
        _cookiesFilePath is null
            ? Array.Empty<string>()
            : ["--cookies", _cookiesFilePath];

    public Task<AuthValidationResult> ValidateAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_cookiesFilePath is null)
        {
            return Task.FromResult(AuthValidationResult.Blocked(
                "Selecciona un archivo cookies.txt en Configuración > Acceso y Sesiones."));
        }

        string fullPath;

        try
        {
            fullPath = Path.GetFullPath(_cookiesFilePath);
        }
        catch (Exception ex) when (
            ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return Task.FromResult(AuthValidationResult.Blocked(
                $"La ruta del archivo de cookies no es válida: {ex.Message}"));
        }

        if (!File.Exists(fullPath))
        {
            return Task.FromResult(AuthValidationResult.Blocked(
                $"No se encontró el archivo de cookies: {fullPath}"));
        }

        return Task.FromResult(AuthValidationResult.Ready());
    }
}
