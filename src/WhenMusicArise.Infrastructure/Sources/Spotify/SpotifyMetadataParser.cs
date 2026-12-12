using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace WhenMusicArise.Infrastructure.Sources.Spotify;

/// <summary>
/// Extrae título y artista de una página pública de Spotify mediante Open
/// Graph, la etiqueta <c>title</c> o JSON-LD. No interpreta datos privados ni
/// contenido protegido.
/// </summary>
public static partial class SpotifyMetadataParser
{
    private static readonly string[] TitleArtistMarkers =
    [
        " - song and lyrics by ",
        " - song by ",
        " - single by ",
        " - album by ",
        " - playlist by "
    ];

    public static SpotifyMetadata? Parse(string html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        var rawTitle = FindMetaContent(html, "og:title") ??
                       FindMetaContent(html, "twitter:title") ??
                       FindTitleTag(html);

        var description = FindMetaContent(html, "og:description") ??
                          FindMetaContent(html, "twitter:description");

        var title = CleanTitle(rawTitle);
        if (string.IsNullOrWhiteSpace(title))
        {
            return null;
        }

        var artist = FindJsonLdArtist(html) ??
                     ExtractArtistFromTitle(rawTitle) ??
                     ExtractArtistFromDescription(description);

        return new SpotifyMetadata(
            title,
            string.IsNullOrWhiteSpace(artist) ? null : artist.Trim());
    }

    private static string? CleanTitle(string? rawTitle)
    {
        if (string.IsNullOrWhiteSpace(rawTitle))
        {
            return null;
        }

        var title = WebUtility.HtmlDecode(rawTitle).Trim();
        title = RemoveSpotifySuffix(title);

        foreach (var marker in TitleArtistMarkers)
        {
            var index = title.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (index > 0)
            {
                title = title[..index].Trim();
                break;
            }
        }

        return string.IsNullOrWhiteSpace(title) ? null : title;
    }

    private static string? ExtractArtistFromTitle(string? rawTitle)
    {
        if (string.IsNullOrWhiteSpace(rawTitle))
        {
            return null;
        }

        var title = RemoveSpotifySuffix(WebUtility.HtmlDecode(rawTitle).Trim());

        foreach (var marker in TitleArtistMarkers)
        {
            var index = title.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (index <= 0)
            {
                continue;
            }

            var artist = title[(index + marker.Length)..].Trim();

            // El sufijo de plataforma ya se eliminó; si aún queda una barra,
            // nos quedamos con el nombre del artista.
            var separator = artist.IndexOf('|', StringComparison.Ordinal);
            if (separator > 0)
            {
                artist = artist[..separator].Trim();
            }

            return string.IsNullOrWhiteSpace(artist) ? null : artist;
        }

        return null;
    }

    private static string? ExtractArtistFromDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        var text = WebUtility.HtmlDecode(description).Trim();

        var spotifyStart = text.IndexOf("Listen to ", StringComparison.OrdinalIgnoreCase);
        if (spotifyStart >= 0)
        {
            var separator = text.IndexOf(". ", StringComparison.Ordinal);
            if (separator >= 0 && separator + 2 < text.Length)
            {
                text = text[(separator + 2)..].Trim();
            }
        }

        foreach (var separator in new[] { '·', '•' })
        {
            var parts = text.Split(
                separator,
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (parts.Length >= 2 && parts[0].Length is > 0 and < 120)
            {
                return parts[0];
            }
        }

        return null;
    }

    private static string RemoveSpotifySuffix(string title)
    {
        var suffixIndex = title.LastIndexOf(" | Spotify", StringComparison.OrdinalIgnoreCase);
        return suffixIndex > 0 ? title[..suffixIndex].Trim() : title;
    }

    private static string? FindMetaContent(string html, string propertyName)
    {
        foreach (Match match in MetaPropertyFirstRegex().Matches(html))
        {
            if (string.Equals(
                    match.Groups["name"].Value,
                    propertyName,
                    StringComparison.OrdinalIgnoreCase))
            {
                return match.Groups["content"].Value;
            }
        }

        foreach (Match match in MetaContentFirstRegex().Matches(html))
        {
            if (string.Equals(
                    match.Groups["name"].Value,
                    propertyName,
                    StringComparison.OrdinalIgnoreCase))
            {
                return match.Groups["content"].Value;
            }
        }

        return null;
    }

    private static string? FindTitleTag(string html)
    {
        var match = TitleTagRegex().Match(html);
        return match.Success ? match.Groups["title"].Value : null;
    }

    private static string? FindJsonLdArtist(string html)
    {
        foreach (Match match in JsonLdRegex().Matches(html))
        {
            try
            {
                using var document = JsonDocument.Parse(match.Groups["json"].Value);
                var artist = FindArtist(document.RootElement);
                if (!string.IsNullOrWhiteSpace(artist))
                {
                    return WebUtility.HtmlDecode(artist).Trim();
                }
            }
            catch (JsonException)
            {
                // El bloque JSON-LD puede estar incompleto; se ignora.
            }
        }

        return null;
    }

    private static string? FindArtist(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    if (string.Equals(property.Name, "byArtist", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(property.Name, "artist", StringComparison.OrdinalIgnoreCase))
                    {
                        var name = FindName(property.Value);
                        if (!string.IsNullOrWhiteSpace(name))
                        {
                            return name;
                        }
                    }

                    if (string.Equals(property.Name, "artists", StringComparison.OrdinalIgnoreCase) &&
                        property.Value.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var artist in property.Value.EnumerateArray())
                        {
                            var name = FindName(artist);
                            if (!string.IsNullOrWhiteSpace(name))
                            {
                                return name;
                            }
                        }
                    }
                }

                foreach (var property in element.EnumerateObject())
                {
                    if (property.Value.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
                    {
                        var nested = FindArtist(property.Value);
                        if (!string.IsNullOrWhiteSpace(nested))
                        {
                            return nested;
                        }
                    }
                }

                break;

            case JsonValueKind.Array:
                foreach (var item in element.EnumerateArray())
                {
                    var nested = FindArtist(item);
                    if (!string.IsNullOrWhiteSpace(nested))
                    {
                        return nested;
                    }
                }

                break;
        }

        return null;
    }

    private static string? FindName(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.String)
        {
            return element.GetString();
        }

        if (element.ValueKind == JsonValueKind.Object &&
            element.TryGetProperty("name", out var nameElement) &&
            nameElement.ValueKind == JsonValueKind.String)
        {
            return nameElement.GetString();
        }

        return null;
    }

    [GeneratedRegex(
        """(?is)<meta[^>]+(?:property|name)\s*=\s*["'](?<name>[^"']+)["'][^>]*content\s*=\s*["'](?<content>[^"']*)["']""")]
    private static partial Regex MetaPropertyFirstRegex();

    [GeneratedRegex(
        """(?is)<meta[^>]+content\s*=\s*["'](?<content>[^"']*)["'][^>]*(?:property|name)\s*=\s*["'](?<name>[^"']+)["']""")]
    private static partial Regex MetaContentFirstRegex();

    [GeneratedRegex("""(?is)<title[^>]*>(?<title>[^<]*)</title>""")]
    private static partial Regex TitleTagRegex();

    [GeneratedRegex(
        """(?is)<script[^>]+type\s*=\s*["']application/ld\+json["'][^>]*>(?<json>.*?)</script>""")]
    private static partial Regex JsonLdRegex();
}
