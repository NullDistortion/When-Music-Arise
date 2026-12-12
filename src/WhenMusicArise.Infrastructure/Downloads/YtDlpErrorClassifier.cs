using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;

namespace WhenMusicArise.Infrastructure.Downloads;

/// <summary>
/// Clasifica la salida de <c>yt-dlp</c> en motivos accionables para la UI.
/// </summary>
public sealed class YtDlpErrorClassifier
{
    private static readonly string[] AgeRestrictionPatterns =
    [
        "sign in to confirm your age",
        "confirm your age",
        "age-restricted",
        "age restricted",
        "inappropriate for some users",
        "age verification"
    ];

    private static readonly string[] BotOrSignaturePatterns =
    [
        "sign in to confirm you're not a bot",
        "sign in to confirm you’re not a bot",
        "not a bot",
        "http error 403",
        "403: forbidden",
        "unable to extract",
        "signature extraction",
        "nsig extraction",
        "failed to extract any player response",
        "player response",
        "js runtime",
        "deno"
    ];

    private static readonly string[] PrivateOrMembersPatterns =
    [
        "private video",
        "video is private",
        "members-only",
        "members only",
        "channel's members",
        "channel’s members",
        "join this channel",
        "subscriber-only",
        "subscribers only"
    ];

    private static readonly string[] GeoBlockedPatterns =
    [
        "not available in your country",
        "available in your country",
        "not made this video available in your country",
        "geo restricted",
        "geo-restricted",
        "blocked in your country",
        "not available in your region"
    ];

    private static readonly string[] UnavailablePatterns =
    [
        "video unavailable",
        "video is unavailable",
        "has been removed",
        "no longer available",
        "does not exist",
        "account has been terminated",
        "content is not available",
        "this video is not available"
    ];

    public DownloadError Classify(string? output, int exitCode = 0)
    {
        var text = output ?? string.Empty;
        var detail = BuildTechnicalDetail(text);

        if (ContainsAny(text, AgeRestrictionPatterns))
        {
            return new DownloadError(
                DownloadFailureKind.AgeRestricted,
                "El contenido tiene restricción de edad (+18).",
                "Activa cookies en Configuración > Acceso y Sesiones y vuelve a intentarlo.",
                RequiresAuthenticationSetup: true,
                detail);
        }

        if (ContainsAny(text, BotOrSignaturePatterns))
        {
            return new DownloadError(
                DownloadFailureKind.BotOrSignatureBlocked,
                "El sitio bloqueó la solicitud (HTTP 403 o firma no válida).",
                "Actualiza yt-dlp desde Configuración > Estado del Motor y comprueba que el " +
                "runtime JS (deno) esté instalado. Si el bloqueo continúa, activa cookies en " +
                "Configuración > Acceso y Sesiones.",
                RequiresAuthenticationSetup: true,
                detail);
        }

        if (ContainsAny(text, PrivateOrMembersPatterns))
        {
            return new DownloadError(
                DownloadFailureKind.PrivateOrMembersOnly,
                "El contenido es privado o exclusivo para miembros/suscriptores.",
                "Inicia sesión con una cuenta con acceso y activa cookies en " +
                "Configuración > Acceso y Sesiones.",
                RequiresAuthenticationSetup: true,
                detail);
        }

        if (ContainsAny(text, GeoBlockedPatterns))
        {
            return new DownloadError(
                DownloadFailureKind.GeoBlocked,
                "El contenido está restringido geográficamente y no está disponible en tu región.",
                "Prueba con otra fuente o con una cuenta de la región del contenido.",
                RequiresAuthenticationSetup: false,
                detail);
        }

        if (ContainsAny(text, UnavailablePatterns))
        {
            return new DownloadError(
                DownloadFailureKind.Unavailable,
                "El contenido no está disponible: puede haber sido eliminado o el enlace no es válido.",
                "Comprueba el enlace o busca otra fuente.",
                RequiresAuthenticationSetup: false,
                detail);
        }

        return new DownloadError(
            DownloadFailureKind.Unknown,
            $"yt-dlp no pudo completar la descarga (código {exitCode}).",
            "Revisa el detalle técnico y vuelve a intentarlo.",
            RequiresAuthenticationSetup: false,
            detail);
    }

    private static bool ContainsAny(string text, IReadOnlyList<string> patterns)
    {
        foreach (var pattern in patterns)
        {
            if (text.Contains(pattern, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static string BuildTechnicalDetail(string output)
    {
        if (string.IsNullOrWhiteSpace(output))
        {
            return string.Empty;
        }

        var lines = output.Split(
            ['\r', '\n'],
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (lines.Length == 0)
        {
            return string.Empty;
        }

        return string.Join(" | ", lines.TakeLast(3));
    }
}
