namespace WhenMusicArise.Infrastructure.Authentication;

/// <summary>
/// Navegador soportado por <c>yt-dlp --cookies-from-browser</c>, con los
/// nombres de proceso que deben comprobarse antes de iniciar una descarga.
/// </summary>
public sealed record BrowserDefinition(
    string Key,
    string DisplayName,
    bool IsChromiumBased,
    IReadOnlyList<string> ProcessNames);

/// <summary>
/// Catálogo compartido por la UI y las estrategias de autenticación.
/// </summary>
public static class BrowserCatalog
{
    public const string FirefoxKey = "firefox";
    public const string ChromeKey = "chrome";
    public const string EdgeKey = "edge";
    public const string BraveKey = "brave";

    private static readonly BrowserDefinition[] Definitions =
    [
        new(
            FirefoxKey,
            "Firefox",
            IsChromiumBased: false,
            ["firefox", "firefox-bin", "Firefox"]),
        new(
            ChromeKey,
            "Chrome",
            IsChromiumBased: true,
            ["chrome", "google-chrome", "google-chrome-stable", "Google Chrome"]),
        new(
            EdgeKey,
            "Edge",
            IsChromiumBased: true,
            ["msedge", "microsoft-edge", "Microsoft Edge"]),
        new(
            BraveKey,
            "Brave",
            IsChromiumBased: true,
            ["brave", "brave-browser", "Brave Browser"]),
        new(
            "chromium",
            "Chromium",
            IsChromiumBased: true,
            ["chromium", "chromium-browser", "Chromium"]),
        new(
            "opera",
            "Opera",
            IsChromiumBased: true,
            ["opera", "Opera"]),
        new(
            "vivaldi",
            "Vivaldi",
            IsChromiumBased: true,
            ["vivaldi", "Vivaldi"]),
        new(
            "safari",
            "Safari",
            IsChromiumBased: false,
            ["Safari"])
    ];

    public static IReadOnlyList<BrowserDefinition> All => Definitions;

    public static bool TryGet(string? key, out BrowserDefinition definition)
    {
        definition = null!;

        if (string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        var normalized = key.Trim();

        foreach (var candidate in Definitions)
        {
            if (string.Equals(candidate.Key, normalized, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(candidate.DisplayName, normalized, StringComparison.OrdinalIgnoreCase))
            {
                definition = candidate;
                return true;
            }
        }

        return false;
    }
}
