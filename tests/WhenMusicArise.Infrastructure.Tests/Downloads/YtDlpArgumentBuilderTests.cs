using System.Text.RegularExpressions;
using WhenMusicArise.Domain.Entities;
using WhenMusicArise.Domain.Enums;
using WhenMusicArise.Infrastructure.Downloads;

namespace WhenMusicArise.Infrastructure.Tests.Downloads;

public sealed class YtDlpArgumentBuilderTests
{
    private static readonly string StagingDirectory = Path.Combine(
        Path.GetTempPath(),
        "when-music-arise-tests",
        "staging");

    private static readonly string OutputDirectory = Path.Combine(
        Path.GetTempPath(),
        "when-music-arise-tests",
        "Music");

    private readonly YtDlpArgumentBuilder _builder = new();

    [Theory]
    [InlineData(
        FileNamingFormat.ArtistAndTrack,
        "%(artist,uploader)s - %(track,title)s.%(ext)s")]
    [InlineData(
        FileNamingFormat.ArtistTrackAndAlbum,
        "%(artist,uploader)s - %(track,title)s%(album& - {}|)s.%(ext)s")]
    [InlineData(
        FileNamingFormat.TrackOnly,
        "%(track,title)s.%(ext)s")]
    public void Build_uses_expected_output_template(
        FileNamingFormat format,
        string expectedTemplate)
    {
        var arguments = Build(new DownloadRequest(
            "https://www.youtube.com/watch?v=abc123",
            OutputDirectory,
            format));

        var outputIndex = IndexOf(arguments, "-o");

        Assert.True(outputIndex >= 0);
        Assert.Equal(
            Path.Combine(StagingDirectory, expectedTemplate),
            arguments[outputIndex + 1]);
    }

    [Fact]
    public void Build_orders_metadata_pipeline_before_parsing()
    {
        var arguments = Build(new DownloadRequest(
            "https://www.youtube.com/watch?v=abc123",
            OutputDirectory));
        var list = arguments.ToList();

        var embedIndex = list.IndexOf("--embed-metadata");
        var replaceIndexes = FindAllIndexes(list, "--replace-in-metadata");
        var parseIndex = list.IndexOf("--parse-metadata");

        Assert.True(embedIndex >= 0);
        Assert.Equal(3, replaceIndexes.Count);
        Assert.True(embedIndex < replaceIndexes[0]);
        Assert.Equal("uploader", list[replaceIndexes[0] + 1]);
        Assert.Equal("title", list[replaceIndexes[1] + 1]);
        Assert.Equal("title", list[replaceIndexes[2] + 1]);
        Assert.True(replaceIndexes[2] < parseIndex);
        Assert.Equal("title:%(artist)s - %(track)s", list[parseIndex + 1]);
    }

    [Fact]
    public void Build_title_cleanup_removes_case_insensitive_suffixes()
    {
        var list = Build(new DownloadRequest(
            "https://www.youtube.com/watch?v=abc123",
            OutputDirectory)).ToList();
        var replaceIndexes = FindAllIndexes(list, "--replace-in-metadata");
        var titlePattern = list[replaceIndexes[2] + 2];

        var cleaned = Regex.Replace(
            "Robe - Un Suspiro Acompasado (Official Video)",
            titlePattern,
            string.Empty,
            RegexOptions.CultureInvariant);

        Assert.Equal("Robe - Un Suspiro Acompasado", cleaned);
    }

    [Fact]
    public void Build_includes_required_conversion_flags()
    {
        var list = Build(new DownloadRequest(
            "https://www.youtube.com/watch?v=abc123",
            OutputDirectory)).ToList();

        Assert.Contains("-x", list);
        Assert.Equal("mp3", ValueOf(list, "--audio-format"));
        Assert.Equal("0", ValueOf(list, "--audio-quality"));
        Assert.Contains("--embed-metadata", list);
        Assert.Contains("--no-playlist", list);
        Assert.Contains("--newline", list);
        Assert.Contains("--windows-filenames", list);
    }

    [Fact]
    public void Build_includes_cookies_when_path_is_provided()
    {
        var list = Build(new DownloadRequest(
            "https://www.youtube.com/watch?v=abc123",
            OutputDirectory,
            CookiesFilePath: "cookies.txt")).ToList();

        Assert.Equal("cookies.txt", ValueOf(list, "--cookies"));
    }

    [Fact]
    public void Build_omits_cookies_when_path_is_empty()
    {
        var list = Build(new DownloadRequest(
            "https://www.youtube.com/watch?v=abc123",
            OutputDirectory,
            CookiesFilePath: "   ")).ToList();

        Assert.DoesNotContain("--cookies", list);
    }

    [Fact]
    public void Build_places_url_last()
    {
        const string url = "https://www.youtube.com/watch?v=abc123";

        var arguments = Build(new DownloadRequest(url, OutputDirectory));

        Assert.Equal(url, arguments[^1]);
    }

    [Fact]
    public void Build_throws_for_unknown_naming_format()
    {
        var request = new DownloadRequest(
            "https://www.youtube.com/watch?v=abc123",
            OutputDirectory,
            (FileNamingFormat)99);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _builder.Build(request, StagingDirectory));
    }

    private IReadOnlyList<string> Build(DownloadRequest request) =>
        _builder.Build(request, StagingDirectory);

    private static int IndexOf(IReadOnlyList<string> arguments, string value)
    {
        for (var index = 0; index < arguments.Count; index++)
        {
            if (string.Equals(arguments[index], value, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }

    private static List<int> FindAllIndexes(IReadOnlyList<string> arguments, string value)
    {
        var indexes = new List<int>();

        for (var index = 0; index < arguments.Count; index++)
        {
            if (string.Equals(arguments[index], value, StringComparison.Ordinal))
            {
                indexes.Add(index);
            }
        }

        return indexes;
    }

    private static string ValueOf(IReadOnlyList<string> arguments, string option)
    {
        var index = IndexOf(arguments, option);
        Assert.True(index >= 0, $"No se encontró la opción '{option}'.");
        Assert.True(index + 1 < arguments.Count, $"La opción '{option}' no tiene valor.");
        return arguments[index + 1];
    }
}
