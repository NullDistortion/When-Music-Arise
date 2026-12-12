using WhenMusicArise.Domain;
using WhenMusicArise.Domain.Enums;
using WhenMusicArise.Infrastructure.Sources;
using WhenMusicArise.Infrastructure.Sources.Spotify;

namespace WhenMusicArise.Infrastructure.Tests.Sources;

public sealed class SourceResolverTests
{
    private readonly MediaSourceResolver _resolver = CreateResolver();

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=abc123", "YouTube")]
    [InlineData("https://youtu.be/abc123", "YouTube")]
    [InlineData("https://music.youtube.com/watch?v=abc123", "YouTube")]
    [InlineData("https://soundcloud.com/artist/track", "SoundCloud")]
    [InlineData("https://soundcloud.com/artist/sets/album", "SoundCloud")]
    [InlineData("https://artist.bandcamp.com/album/record", "Bandcamp y audio libre")]
    [InlineData("https://archive.org/details/concert", "Bandcamp y audio libre")]
    [InlineData("https://www.jamendo.com/track/12345", "Bandcamp y audio libre")]
    [InlineData("https://open.spotify.com/track/abc123", "Spotify")]
    [InlineData("https://example.com/audio.mp3", "Genérico")]
    public void TryResolve_selects_the_expected_strategy(
        string url,
        string expectedPlatform)
    {
        var strategy = _resolver.TryResolve(new Uri(url));

        Assert.NotNull(strategy);
        Assert.Equal(expectedPlatform, strategy.PlatformName);
    }

    [Fact]
    public void TryResolve_returns_null_for_non_http_uri()
    {
        Assert.Null(_resolver.TryResolve(new Uri("ftp://example.com/audio.mp3")));
    }

    [Theory]
    [InlineData(AudioQualityTier.Maximum, "bestaudio/best", "0")]
    [InlineData(AudioQualityTier.Balanced, "bestaudio[abr<=192]/bestaudio/best", "5")]
    [InlineData(AudioQualityTier.Lightweight, "worstaudio/worst", "9")]
    public async Task YouTube_maps_quality_to_valid_ytdlp_arguments(
        AudioQualityTier quality,
        string expectedSelector,
        string expectedAudioQuality)
    {
        var resolved = await _resolver.ResolveAsync(
            new Uri("https://www.youtube.com/watch?v=abc123"),
            quality,
            AudioOutputFormat.Mp3);

        Assert.Equal("YouTube", resolved.PlatformName);
        Assert.Equal("https://www.youtube.com/watch?v=abc123", resolved.TargetUrl);
        Assert.Equal(expectedSelector, resolved.FormatSelector);
        Assert.Equal(expectedAudioQuality, resolved.AudioQuality);
        Assert.False(resolved.IsCollection);
    }

    [Fact]
    public async Task SoundCloud_uses_its_own_bitrate_selector()
    {
        var resolved = await _resolver.ResolveAsync(
            new Uri("https://soundcloud.com/artist/track"),
            AudioQualityTier.Balanced,
            AudioOutputFormat.Mp3);

        Assert.Equal("bestaudio[abr<=128]/bestaudio/best", resolved.FormatSelector);
        Assert.Equal("5", resolved.AudioQuality);
    }

    [Fact]
    public async Task Native_best_format_does_not_request_mp3_conversion_quality()
    {
        var resolved = await _resolver.ResolveAsync(
            new Uri("https://www.youtube.com/watch?v=abc123"),
            AudioQualityTier.Maximum,
            AudioOutputFormat.NativeBest);

        Assert.Equal(AudioOutputFormat.NativeBest, resolved.OutputFormat);
        Assert.Null(resolved.AudioQuality);
    }

    [Theory]
    [InlineData("https://www.youtube.com/playlist?list=PL123", true)]
    [InlineData("https://www.youtube.com/watch?v=abc123&list=PL123", false)]
    [InlineData("https://soundcloud.com/artist/sets/album", true)]
    [InlineData("https://soundcloud.com/artist/track", false)]
    [InlineData("https://artist.bandcamp.com/album/record", true)]
    [InlineData("https://archive.org/details/concert", true)]
    public async Task Collection_urls_are_detected(
        string url,
        bool expectedCollection)
    {
        var resolved = await _resolver.ResolveAsync(
            new Uri(url),
            AudioQualityTier.Maximum,
            AudioOutputFormat.Mp3);

        Assert.Equal(expectedCollection, resolved.IsCollection);
    }

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=abc123")]
    [InlineData("https://soundcloud.com/artist/track")]
    [InlineData("https://artist.bandcamp.com/album/record")]
    [InlineData("https://open.spotify.com/track/abc123")]
    [InlineData("https://example.com/audio.mp3")]
    public async Task Every_strategy_honors_quality_and_output_format(string url)
    {
        var balanced = await _resolver.ResolveAsync(
            new Uri(url),
            AudioQualityTier.Balanced,
            AudioOutputFormat.Mp3);

        Assert.False(string.IsNullOrWhiteSpace(balanced.FormatSelector));
        Assert.Equal("5", balanced.AudioQuality);

        var native = await _resolver.ResolveAsync(
            new Uri(url),
            AudioQualityTier.Lightweight,
            AudioOutputFormat.NativeBest);

        Assert.Equal("worstaudio/worst", native.FormatSelector);
        Assert.Null(native.AudioQuality);
    }

    [Fact]
    public async Task Spotify_track_builds_a_youtube_music_search()
    {
        var provider = new StubSpotifyProvider(
            new SpotifyMetadata("Bohemian Rhapsody", "Queen"));
        var resolver = CreateResolver(provider);

        var resolved = await resolver.ResolveAsync(
            new Uri("https://open.spotify.com/track/abc123"),
            AudioQualityTier.Maximum,
            AudioOutputFormat.Mp3);

        Assert.Equal("Spotify", resolved.PlatformName);
        Assert.Equal("ytsearch1:Queen - Bohemian Rhapsody", resolved.TargetUrl);
        Assert.False(resolved.IsCollection);
        Assert.NotNull(resolved.InformationNotice);
        Assert.Contains(
            "YouTube Music",
            resolved.InformationNotice,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Spotify_playlist_builds_a_collection_search_by_name()
    {
        var provider = new StubSpotifyProvider(
            new SpotifyMetadata("Road Trip", null));
        var resolver = CreateResolver(provider);

        var resolved = await resolver.ResolveAsync(
            new Uri("https://open.spotify.com/playlist/abc123"),
            AudioQualityTier.Balanced,
            AudioOutputFormat.Mp3);

        Assert.Equal("ytsearch1:Road Trip", resolved.TargetUrl);
        Assert.True(resolved.IsCollection);
    }

    [Fact]
    public async Task Spotify_without_public_metadata_throws_actionable_error()
    {
        var resolver = CreateResolver(new StubSpotifyProvider(null));

        var exception = await Assert.ThrowsAsync<MediaSourceResolutionException>(() =>
            resolver.ResolveAsync(
                new Uri("https://open.spotify.com/track/abc123"),
                AudioQualityTier.Maximum,
                AudioOutputFormat.Mp3));

        Assert.Contains("metadatos públicos", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Spotify_rejects_urls_without_track_album_or_playlist()
    {
        var resolver = CreateResolver();

        await Assert.ThrowsAsync<MediaSourceResolutionException>(() =>
            resolver.ResolveAsync(
                new Uri("https://open.spotify.com/user/someone"),
                AudioQualityTier.Maximum,
                AudioOutputFormat.Mp3));
    }

    [Fact]
    public async Task Unknown_hosts_fall_back_to_generic_strategy()
    {
        var resolved = await _resolver.ResolveAsync(
            new Uri("https://example.com/podcast/episode"),
            AudioQualityTier.Lightweight,
            AudioOutputFormat.NativeBest);

        Assert.Equal("Genérico", resolved.PlatformName);
        Assert.Equal("worstaudio/worst", resolved.FormatSelector);
        Assert.Null(resolved.AudioQuality);
    }

    private static MediaSourceResolver CreateResolver(
        ISpotifyMetadataProvider? spotifyProvider = null) =>
        new(
        [
            new YouTubeSourceStrategy(),
            new SoundCloudSourceStrategy(),
            new BandcampAndFreeAudioStrategy(),
            new SpotifyMetadataBridgeStrategy(
                spotifyProvider ?? new StubSpotifyProvider(
                    new SpotifyMetadata("Track", "Artist"))),
            new FallbackGenericStrategy()
        ]);

    private sealed class StubSpotifyProvider(SpotifyMetadata? metadata)
        : ISpotifyMetadataProvider
    {
        public Task<SpotifyMetadata?> GetMetadataAsync(
            Uri uri,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(metadata);
    }
}
