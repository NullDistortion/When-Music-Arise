namespace WhenMusicArise.Domain.Enums;

/// <summary>
/// Motivo de fallo identificado al interpretar la salida de <c>yt-dlp</c>.
/// </summary>
public enum DownloadFailureKind
{
    Unknown = 0,
    AgeRestricted = 1,
    BotOrSignatureBlocked = 2,
    PrivateOrMembersOnly = 3,
    GeoBlocked = 4,
    Unavailable = 5
}
