using WhenMusicArise.Domain.Enums;
using WhenMusicArise.Infrastructure.Downloads;

namespace WhenMusicArise.Infrastructure.Tests.Downloads;

public sealed class YtDlpProgressParserTests
{
    private readonly YtDlpProgressParser _parser = new();

    [Theory]
    [InlineData("[download]  45.2% of 3.50MiB at 1.00MiB/s ETA 00:02", 45.2)]
    [InlineData("  [download] 100% of 3.50MiB in 00:02", 100)]
    [InlineData("[download]  0.0% of 3.50MiB", 0)]
    [InlineData("[download] 150% of 3.50MiB", 100)]
    public void TryParse_parses_download_percentage(string line, double expectedPercentage)
    {
        var parsed = _parser.TryParse(line, out var progress);

        Assert.True(parsed);
        Assert.NotNull(progress);
        Assert.Equal(DownloadStage.Downloading, progress.Stage);
        Assert.Equal(expectedPercentage, progress.Percentage, precision: 1);
        Assert.Contains("%", progress.StatusMessage, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("[ExtractAudio] Destination: C:\\Music\\Song.mp3")]
    [InlineData("[ffmpeg] Adding thumbnail to output file")]
    public void TryParse_detects_conversion_stage(string line)
    {
        var parsed = _parser.TryParse(line, out var progress);

        Assert.True(parsed);
        Assert.NotNull(progress);
        Assert.Equal(DownloadStage.Converting, progress.Stage);
        Assert.Equal(100, progress.Percentage);
    }

    [Theory]
    [InlineData("[youtube] Extracting URL: https://www.youtube.com/watch?v=abc123")]
    [InlineData("[info] Available formats for abc123")]
    [InlineData("ERROR: Video unavailable")]
    [InlineData("")]
    public void TryParse_ignores_unrelated_lines(string line)
    {
        var parsed = _parser.TryParse(line, out var progress);

        Assert.False(parsed);
        Assert.Null(progress);
    }
}
