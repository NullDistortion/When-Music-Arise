using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace WhenMusicArise.Infrastructure.Binaries;

/// <summary>Respuesta de la consulta al release más reciente.</summary>
public sealed record GitHubReleaseResponse(
    bool NotModified,
    GitHubRelease? Release,
    string? ETag);

/// <summary>
/// Cliente de la API pública de GitHub Releases con soporte de <c>ETag</c> para
/// obtener respuestas <c>304 Not Modified</c> sin consumir cuota.
/// </summary>
public sealed class GitHubReleaseClient
{
    public static readonly Uri LatestYtDlpReleaseUri =
        new("https://api.github.com/repos/yt-dlp/yt-dlp/releases/latest");

    private static readonly ProductInfoHeaderValue UserAgent =
        new("WhenMusicArise", "1.0");

    private readonly HttpClient _httpClient;

    public GitHubReleaseClient(HttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    public async Task<GitHubReleaseResponse> GetLatestReleaseAsync(
        string? etag,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, LatestYtDlpReleaseUri);
        request.Headers.UserAgent.Add(UserAgent);
        request.Headers.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

        if (!string.IsNullOrWhiteSpace(etag))
        {
            request.Headers.TryAddWithoutValidation("If-None-Match", etag.Trim());
        }

        using var response = await _httpClient
            .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);

        var responseEtag = response.Headers.ETag?.ToString();

        if (response.StatusCode == HttpStatusCode.NotModified)
        {
            return new GitHubReleaseResponse(
                NotModified: true,
                Release: null,
                ETag: responseEtag ?? etag);
        }

        if (!response.IsSuccessStatusCode)
        {
            var reason = response.StatusCode == HttpStatusCode.Forbidden
                ? " GitHub podría estar limitando las consultas; inténtalo más tarde."
                : string.Empty;

            throw new HttpRequestException(
                $"GitHub respondió {(int)response.StatusCode} {response.ReasonPhrase}.{reason}",
                inner: null,
                response.StatusCode);
        }

        var json = await response.Content
            .ReadAsStringAsync(cancellationToken)
            .ConfigureAwait(false);

        var release = GitHubReleaseParser.Parse(json);
        return new GitHubReleaseResponse(
            NotModified: false,
            Release: release,
            ETag: responseEtag);
    }
}
