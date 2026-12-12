using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Infrastructure.Authentication;

/// <summary>
/// Construye la estrategia de autenticación configurada para cada descarga.
/// </summary>
public sealed class AuthStrategyFactory : IAuthStrategyFactory
{
    private readonly IBrowserProcessProbe _processProbe;

    public AuthStrategyFactory(IBrowserProcessProbe processProbe)
    {
        _processProbe = processProbe
            ?? throw new ArgumentNullException(nameof(processProbe));
    }

    public IAuthStrategy Create(
        PreferredAuthMode mode,
        string? browser,
        string? cookiesFilePath) => mode switch
    {
        PreferredAuthMode.Anonymous => new AnonymousAuthStrategy(),
        PreferredAuthMode.BrowserCookies => new BrowserCookiesAuthStrategy(
            browser,
            _processProbe),
        PreferredAuthMode.CookiesFile => new CookiesFileAuthStrategy(cookiesFilePath),
        _ => throw new ArgumentOutOfRangeException(
            nameof(mode),
            mode,
            "El modo de autenticación no es válido.")
    };
}
