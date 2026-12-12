using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Infrastructure.Authentication;

/// <summary>
/// Autenticación mediante <c>--cookies-from-browser</c>. Antes de iniciar la
/// descarga comprueba que los navegadores Chromium estén completamente
/// cerrados para evitar bloqueos de cifrado de cookies.
/// </summary>
public sealed class BrowserCookiesAuthStrategy : IAuthStrategy
{
    private readonly string _browserKey;
    private readonly IBrowserProcessProbe _processProbe;

    public BrowserCookiesAuthStrategy(
        string? browserKey,
        IBrowserProcessProbe processProbe)
    {
        // Firefox es la opción recomendada en Windows y evita los bloqueos de
        // App-Bound Encryption de Chromium; se usa como valor seguro por defecto.
        _browserKey = string.IsNullOrWhiteSpace(browserKey)
            ? BrowserCatalog.FirefoxKey
            : browserKey.Trim();

        _processProbe = processProbe
            ?? throw new ArgumentNullException(nameof(processProbe));
    }

    public PreferredAuthMode Mode => PreferredAuthMode.BrowserCookies;

    public IReadOnlyList<string> BuildArguments()
    {
        var browser = BrowserCatalog.TryGet(_browserKey, out var definition)
            ? definition.Key
            : _browserKey;

        return ["--cookies-from-browser", browser];
    }

    public Task<AuthValidationResult> ValidateAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!BrowserCatalog.TryGet(_browserKey, out var browser))
        {
            return Task.FromResult(AuthValidationResult.Blocked(
                "Selecciona un navegador compatible en Configuración > Acceso y Sesiones."));
        }

        if (browser.IsChromiumBased && _processProbe.IsRunning(browser.Key))
        {
            return Task.FromResult(AuthValidationResult.Blocked(
                $"Cierra completamente {browser.DisplayName} (incluyendo procesos en segundo " +
                "plano) o selecciona Firefox para descargar contenido con restricción de edad."));
        }

        return Task.FromResult(AuthValidationResult.Ready());
    }
}
