using WhenMusicArise.Infrastructure.Sources.Spotify;

namespace WhenMusicArise.Infrastructure.Tests.Sources;

public sealed class SpotifyMetadataParserTests
{
    [Fact]
    public void Parse_reads_open_graph_title_and_description()
    {
        const string html = """
            <html>
              <head>
                <meta property="og:title" content="Bohemian Rhapsody" />
                <meta property="og:description" content="Queen · A Night at the Opera · 1975" />
              </head>
            </html>
            """;

        var metadata = SpotifyMetadataParser.Parse(html);

        Assert.NotNull(metadata);
        Assert.Equal("Bohemian Rhapsody", metadata.Title);
        Assert.Equal("Queen", metadata.Artist);
    }

    [Fact]
    public void Parse_supports_content_before_property()
    {
        const string html = """
            <meta content="Numb" property="og:title">
            <meta content="Linkin Park · Meteora · 2003" property="og:description">
            """;

        var metadata = SpotifyMetadataParser.Parse(html);

        Assert.NotNull(metadata);
        Assert.Equal("Numb", metadata.Title);
        Assert.Equal("Linkin Park", metadata.Artist);
    }

    [Fact]
    public void Parse_reads_json_ld_by_artist()
    {
        const string html = """
            <html>
              <head>
                <meta property="og:title" content="Still Loving You" />
                <script type="application/ld+json">
                  {
                    "@type": "MusicRecording",
                    "name": "Still Loving You",
                    "byArtist": { "name": "Scorpions" }
                  }
                </script>
              </head>
            </html>
            """;

        var metadata = SpotifyMetadataParser.Parse(html);

        Assert.NotNull(metadata);
        Assert.Equal("Still Loving You", metadata.Title);
        Assert.Equal("Scorpions", metadata.Artist);
    }

    [Fact]
    public void Parse_extracts_artist_from_title_tag_pattern()
    {
        const string html = """
            <html>
              <head>
                <title>Song - song and lyrics by The Artist | Spotify</title>
              </head>
            </html>
            """;

        var metadata = SpotifyMetadataParser.Parse(html);

        Assert.NotNull(metadata);
        Assert.Equal("Song", metadata.Title);
        Assert.Equal("The Artist", metadata.Artist);
    }

    [Fact]
    public void Parse_decodes_html_entities()
    {
        const string html = """
            <meta property="og:title" content="Rock &amp; Roll" />
            <meta property="og:description" content="Led Zeppelin · Led Zeppelin IV · 1971" />
            """;

        var metadata = SpotifyMetadataParser.Parse(html);

        Assert.NotNull(metadata);
        Assert.Equal("Rock & Roll", metadata.Title);
        Assert.Equal("Led Zeppelin", metadata.Artist);
    }

    [Fact]
    public void Parse_returns_null_when_page_has_no_metadata()
    {
        Assert.Null(SpotifyMetadataParser.Parse("<html><body>Nada</body></html>"));
        Assert.Null(SpotifyMetadataParser.Parse(string.Empty));
    }
}
