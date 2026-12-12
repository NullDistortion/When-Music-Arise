using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Infrastructure.Authentication;

/// <summary>
/// Estrategia por defecto: no envía cookies a <c>yt-dlp</c>.
/// </summary>
public sealed class AnonymousAuthStrategy : IAuthStrategy
{
    public PreferredAuthMode Mode => PreferredAuthMode.Anonymous;

    public IReadOnlyList<string> BuildArguments() => Array.Empty<string>();

    public Task<AuthValidationResult> ValidateAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(AuthValidationResult.Ready());
    }
}
