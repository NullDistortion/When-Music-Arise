using System.Net.Http.Headers;
using System.Text.Json;

namespace WhenMusicArise.Infrastructure.Sources.Spotify;

/// <summary>
/// Combina el endpoint público oEmbed con la página abierta de Spotify para
/// recuperar título y artista. Si una de las dos fuentes falla, se conserva la
/// información de la otra.
/// </summary>
public sealed class SpotifyMetadataClient : ISpotifyMetadataProvider
{
    private static readonly ProductInfoHeaderValue UserAgent =
        new("WhenMusicArise", "1.0");

    private readonly HttpClient _httpClient;

    public SpotifyMetadataClient(HttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    public async Task<SpotifyMetadata?> GetMetadataAsync(
        Uri uri,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(uri);
        cancellationToken.ThrowIfCancellationRequested();

        var oEmbedTask = TryGetOEmbedAsync(uri, cancellationToken);
        var pageTask = TryGetPageMetadataAsync(uri, cancellationToken);

        await Task.WhenAll(oEmbedTask, pageTask).ConfigureAwait(false);

        var oEmbed = await oEmbedTask.ConfigureAwait(false);
        var page = await pageTask.ConfigureAwait(false);

        var title = page?.Title ?? oEmbed?.Title;
        if (string.IsNullOrWhiteSpace(title))
        {
            return null;
        }

        var artist = page?.Artist ?? oEmbed?.Artist;
        if (string.Equals(artist, "Spotify", StringComparison.OrdinalIgnoreCase))
        {
            artist = null;
        }

        return new SpotifyMetadata(title.Trim(), string.IsNullOrWhiteSpace(artist)
            ? null
            : artist.Trim());
    }

    private async Task<SpotifyMetadata?> TryGetOEmbedAsync(
        Uri uri,
        CancellationToken cancellationToken)
    {
        var oEmbedUri = new Uri(
            "https://open.spotify.com/oembed?url=" +
            Uri.EscapeDataString(uri.AbsoluteUri));

        var json = await TryGetStringAsync(oEmbedUri, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("title", out var titleElement) ||
                titleElement.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            var title = titleElement.GetString();
            string? artist = null;

            if (root.TryGetProperty("author_name", out var authorElement) &&
                authorElement.ValueKind == JsonValueKind.String)
            {
                artist = authorElement.GetString();
            }

            return string.IsNullOrWhiteSpace(title)
                ? null
                : new SpotifyMetadata(title.Trim(), artist);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private async Task<SpotifyMetadata?> TryGetPageMetadataAsync(
        Uri uri,
        CancellationToken cancellationToken)
    {
        var html = await TryGetStringAsync(uri, cancellationToken).ConfigureAwait(false);
        return string.IsNullOrWhiteSpace(html)
            ? null
            : SpotifyMetadataParser.Parse(html);
    }

    private async Task<string?> TryGetStringAsync(
        Uri uri,
        CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.UserAgent.Add(UserAgent);
            request.Headers.AcceptLanguage.ParseAdd("es-ES,es;q=0.9,en;q=0.8");

            using var response = await _httpClient
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            return await response.Content
                .ReadAsStringAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex) when (
            ex is HttpRequestException or IOException or NotSupportedException)
        {
            return null;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Timeout de la comprobación de metadatos: la estrategia mostrará
            // un error comprensible.
            return null;
        }
    }
}
