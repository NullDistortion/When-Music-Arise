namespace WhenMusicArise.Domain.Entities;

/// <summary>
/// Resultado de la comprobación preventiva de una estrategia de autenticación.
/// </summary>
public sealed record AuthValidationResult(bool IsReady, string? ErrorMessage)
{
    public static AuthValidationResult Ready() => new(true, null);

    public static AuthValidationResult Blocked(string errorMessage)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(errorMessage);
        return new(false, errorMessage);
    }
}
