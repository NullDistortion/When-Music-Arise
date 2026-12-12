using WhenMusicArise.Domain.Enums;
using WhenMusicArise.Infrastructure.Downloads;

namespace WhenMusicArise.Infrastructure.Tests.Downloads;

public sealed class ErrorClassifierTests
{
    private readonly YtDlpErrorClassifier _classifier = new();

    [Theory]
    [InlineData(
        "ERROR: [youtube] abc123: Sign in to confirm your age. This video may be " +
        "inappropriate for some users.",
        DownloadFailureKind.AgeRestricted)]
    [InlineData(
        "ERROR: [youtube] abc123: Sign in to confirm you’re not a bot. Use " +
        "--cookies-from-browser or --cookies for the authentication.",
        DownloadFailureKind.BotOrSignatureBlocked)]
    [InlineData(
        "ERROR: unable to download video data: HTTP Error 403: Forbidden",
        DownloadFailureKind.BotOrSignatureBlocked)]
    [InlineData(
        "ERROR: [youtube] abc123: Unable to extract player response",
        DownloadFailureKind.BotOrSignatureBlocked)]
    [InlineData(
        "ERROR: [youtube] abc123: Private video. Sign in if you've been granted access " +
        "to this content",
        DownloadFailureKind.PrivateOrMembersOnly)]
    [InlineData(
        "ERROR: [youtube] abc123: This video is available to this channel's members on " +
        "level: Plus",
        DownloadFailureKind.PrivateOrMembersOnly)]
    [InlineData(
        "ERROR: [youtube] abc123: The uploader has not made this video available in your " +
        "country",
        DownloadFailureKind.GeoBlocked)]
    [InlineData(
        "ERROR: [youtube] abc123: Video unavailable",
        DownloadFailureKind.Unavailable)]
    [InlineData(
        "ERROR: [youtube] abc123: This video has been removed by the uploader",
        DownloadFailureKind.Unavailable)]
    public void Classify_detects_real_ytdlp_messages(
        string output,
        DownloadFailureKind expectedKind)
    {
        var error = _classifier.Classify(output, exitCode: 1);

        Assert.Equal(expectedKind, error.Kind);
    }

    [Fact]
    public void Age_restriction_has_precedence_over_bot_message()
    {
        var error = _classifier.Classify(
            "ERROR: Sign in to confirm your age. Sign in to confirm you're not a bot.",
            1);

        Assert.Equal(DownloadFailureKind.AgeRestricted, error.Kind);
    }

    [Fact]
    public void Age_restriction_recommends_configuring_cookies_in_spanish()
    {
        var error = _classifier.Classify(
            "ERROR: [youtube] abc123: Sign in to confirm your age",
            1);
        var message = error.ToUserMessage();

        Assert.True(error.RequiresAuthenticationSetup);
        Assert.Contains("restricción de edad", message, StringComparison.Ordinal);
        Assert.Contains("Configuración > Acceso y Sesiones", message, StringComparison.Ordinal);
    }

    [Fact]
    public void Bot_block_recommends_updating_ytdlp_and_deno()
    {
        var error = _classifier.Classify(
            "ERROR: unable to download video data: HTTP Error 403: Forbidden",
            1);
        var message = error.ToUserMessage();

        Assert.True(error.RequiresAuthenticationSetup);
        Assert.Contains("actualiza yt-dlp", message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("deno", message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Geo_block_is_not_marked_as_authentication_problem()
    {
        var error = _classifier.Classify(
            "ERROR: The uploader has not made this video available in your country",
            1);

        Assert.False(error.RequiresAuthenticationSetup);
        Assert.Contains("región", error.ToUserMessage(), StringComparison.Ordinal);
    }

    [Fact]
    public void Unknown_errors_keep_the_last_lines_as_technical_detail()
    {
        var error = _classifier.Classify(
            "WARNING: something\nERROR: unexpected parser failure\nsecond line",
            2);
        var message = error.ToUserMessage();

        Assert.Equal(DownloadFailureKind.Unknown, error.Kind);
        Assert.Contains("código 2", message, StringComparison.Ordinal);
        Assert.Contains("unexpected parser failure", message, StringComparison.Ordinal);
    }

    [Fact]
    public void Empty_output_returns_unknown_error_with_exit_code()
    {
        var error = _classifier.Classify(string.Empty, exitCode: 7);

        Assert.Equal(DownloadFailureKind.Unknown, error.Kind);
        Assert.Contains("código 7", error.ToUserMessage(), StringComparison.Ordinal);
    }
}
