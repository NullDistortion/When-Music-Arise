using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Domain.Contracts;

/// <summary>
/// Estrategia de autenticación aplicable a una descarga (anónima, cookies del
/// navegador o archivo de cookies).
/// </summary>
public interface IAuthStrategy
{
    PreferredAuthMode Mode { get; }

    /// <summary>Argumentos de <c>yt-dlp</c> que activan la autenticación.</summary>
    IReadOnlyList<string> BuildArguments();

    /// <summary>Comprobaciones preventivas antes de iniciar el proceso externo.</summary>
    Task<AuthValidationResult> ValidateAsync(CancellationToken cancellationToken = default);
}
