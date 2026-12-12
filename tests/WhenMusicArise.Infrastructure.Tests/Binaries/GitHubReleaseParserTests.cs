using System.Net;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Text;
using WhenMusicArise.Infrastructure.Binaries;

namespace WhenMusicArise.Infrastructure.Tests.Binaries;

public sealed class GitHubReleaseParserTests
{
    private const string ReleaseJson = """
        {
          "tag_name": "2025.12.12",
          "assets": [
            {
              "name": "yt-dlp",
              "browser_download_url": "https://example.test/yt-dlp"
            },
            {
              "name": "yt-dlp.exe",
              "browser_download_url": "https://example.test/yt-dlp.exe"
            },
            {
              "name": "yt-dlp_linux",
              "browser_download_url": "https://example.test/yt-dlp_linux"
            },
            {
              "name": "yt-dlp_macos",
              "browser_download_url": "https://example.test/yt-dlp_macos"
            },
            {
              "name": "SHA2-256SUMS",
              "browser_download_url": "https://example.test/SHA2-256SUMS"
            }
          ]
        }
        """;

    [Fact]
    public void Parse_reads_tag_and_assets()
    {
        var release = GitHubReleaseParser.Parse(ReleaseJson);

        Assert.Equal("2025.12.12", release.TagName);
        Assert.Equal(5, release.Assets.Count);
        Assert.NotNull(GitHubReleaseParser.FindAsset(release, "yt-dlp.exe"));
        Assert.NotNull(GitHubReleaseParser.FindAsset(release, "SHA2-256SUMS"));
        Assert.Null(GitHubReleaseParser.FindAsset(release, "missing"));
    }

    [Fact]
    public void Parse_removes_the_v_prefix_from_the_tag()
    {
        var release = GitHubReleaseParser.Parse(
            """{ "tag_name": "v2025.12.12", "assets": [] }""");

        Assert.Equal("2025.12.12", release.TagName);
    }

    [Fact]
    public void Parse_rejects_json_without_tag()
    {
        Assert.Throws<System.Text.Json.JsonException>(
            () => GitHubReleaseParser.Parse("""{ "assets": [] }"""));
    }

    [Fact]
    public void Windows_x64_selects_the_windows_executable()
    {
        Assert.Equal(
            "yt-dlp.exe",
            GitHubReleaseParser.SelectYtDlpAssetName(OSPlatform.Windows, Architecture.X64));
    }

    [Fact]
    public void Linux_x64_selects_the_linux_binary()
    {
        Assert.Equal(
            "yt-dlp_linux",
            GitHubReleaseParser.SelectYtDlpAssetName(OSPlatform.Linux, Architecture.X64));
    }

    [Fact]
    public void Linux_arm64_selects_the_linux_arm_binary()
    {
        Assert.Equal(
            "yt-dlp_linux_aarch64",
            GitHubReleaseParser.SelectYtDlpAssetName(OSPlatform.Linux, Architecture.Arm64));
    }

    [Theory]
    [InlineData("X64")]
    [InlineData("Arm64")]
    public void Mac_selects_the_universal_macos_binary(string architectureName)
    {
        var architecture = Enum.Parse<Architecture>(architectureName);

        Assert.Equal(
            "yt-dlp_macos",
            GitHubReleaseParser.SelectYtDlpAssetName(OSPlatform.OSX, architecture));
    }

    [Fact]
    public void Unsupported_platform_has_no_asset()
    {
        Assert.Null(
            GitHubReleaseParser.SelectYtDlpAssetName(
                OSPlatform.Create("FREEBSD"),
                Architecture.X64));
    }

    [Fact]
    public async Task Client_returns_not_modified_and_sends_the_stored_etag()
    {
        var handler = new StubHttpMessageHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.NotModified);
            response.Headers.ETag = new EntityTagHeaderValue("\"etag-2\"");
            return response;
        });
        using var httpClient = new HttpClient(handler);
        var client = new GitHubReleaseClient(httpClient);

        var response = await client.GetLatestReleaseAsync("\"etag-1\"");

        Assert.True(response.NotModified);
        Assert.Null(response.Release);
        Assert.Equal("\"etag-2\"", response.ETag);

        var request = Assert.Single(handler.Requests);
        Assert.True(
            request.Headers.TryGetValues("If-None-Match", out var values),
            "No se envió la cabecera If-None-Match.");
        Assert.Contains("\"etag-1\"", values);
        Assert.Contains("WhenMusicArise", request.Headers.UserAgent.ToString());
    }

    [Fact]
    public async Task Client_parses_a_200_response_and_exposes_the_etag()
    {
        var handler = new StubHttpMessageHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    ReleaseJson,
                    Encoding.UTF8,
                    "application/json")
            };
            response.Headers.ETag = new EntityTagHeaderValue("\"etag-200\"");
            return response;
        });
        using var httpClient = new HttpClient(handler);
        var client = new GitHubReleaseClient(httpClient);

        var response = await client.GetLatestReleaseAsync(etag: null);

        Assert.False(response.NotModified);
        Assert.NotNull(response.Release);
        Assert.Equal("2025.12.12", response.Release.TagName);
        Assert.Equal("\"etag-200\"", response.ETag);
        Assert.DoesNotContain(
            "If-None-Match",
            handler.Requests[0].Headers.Select(header => header.Key));
    }

    [Fact]
    public async Task Client_reports_non_success_statuses()
    {
        var handler = new StubHttpMessageHandler(
            _ => new HttpResponseMessage(HttpStatusCode.Forbidden));
        using var httpClient = new HttpClient(handler);
        var client = new GitHubReleaseClient(httpClient);

        var exception = await Assert.ThrowsAsync<HttpRequestException>(
            () => client.GetLatestReleaseAsync(etag: null));

        Assert.Contains("403", exception.Message, StringComparison.Ordinal);
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _handler;

        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> handler)
        {
            _handler = handler;
        }

        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(_handler(request));
        }
    }
}
