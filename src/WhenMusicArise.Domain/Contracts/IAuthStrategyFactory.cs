using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Domain.Contracts;

/// <summary>
/// Crea la estrategia de autenticación correspondiente a la configuración
/// persistida del usuario.
/// </summary>
public interface IAuthStrategyFactory
{
    IAuthStrategy Create(
        PreferredAuthMode mode,
        string? browser,
        string? cookiesFilePath);
}
