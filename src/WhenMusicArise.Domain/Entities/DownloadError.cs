using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Domain.Entities;

/// <summary>
/// Fallo de descarga ya clasificado y traducido a instrucciones accionables.
/// </summary>
public sealed record DownloadError(
    DownloadFailureKind Kind,
    string Summary,
    string? ActionHint,
    bool RequiresAuthenticationSetup,
    string? TechnicalDetail = null)
{
    public string ToUserMessage() => BuildMessage(includeActionHint: true);

    /// <summary>
    /// Mensaje sin la sugerencia accionable, que la UI muestra por separado.
    /// </summary>
    public string ToDiagnosticMessage() => BuildMessage(includeActionHint: false);

    private string BuildMessage(bool includeActionHint)
    {
        var parts = new List<string>(3) { Summary };

        if (includeActionHint && !string.IsNullOrWhiteSpace(ActionHint))
        {
            parts.Add(ActionHint);
        }

        if (!string.IsNullOrWhiteSpace(TechnicalDetail))
        {
            parts.Add($"Detalle técnico: {TechnicalDetail}");
        }

        return string.Join(" ", parts);
    }
}
