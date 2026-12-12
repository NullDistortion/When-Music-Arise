using WhenMusicArise.Domain.Contracts;
using WhenMusicArise.Infrastructure.Tagging;

namespace WhenMusicArise.Infrastructure.Tests.Tagging;

public sealed class TaggerStrategyResolverTests
{
    private const string ExistingExecutable = @"C:\Tools\picard.exe";

    [Fact]
    public void Resolve_returns_configured_strategy_when_available()
    {
        var builtIn = new StubTaggerStrategy(TaggerStrategyIds.BuiltIn, _ => true);
        var picard = new StubTaggerStrategy(
            TaggerStrategyIds.MusicBrainzPicard,
            path => string.Equals(path, ExistingExecutable, StringComparison.Ordinal));
        var resolver = new TaggerStrategyResolver([builtIn, picard]);

        var resolved = resolver.Resolve(TaggerStrategyIds.MusicBrainzPicard, ExistingExecutable);

        Assert.Same(picard, resolved);
    }

    [Fact]
    public void Resolve_falls_back_to_built_in_when_executable_is_missing()
    {
        var builtIn = new StubTaggerStrategy(TaggerStrategyIds.BuiltIn, _ => true);
        var picard = new StubTaggerStrategy(TaggerStrategyIds.MusicBrainzPicard, _ => false);
        var mp3tag = new StubTaggerStrategy(TaggerStrategyIds.Mp3tag, _ => false);
        var resolver = new TaggerStrategyResolver([builtIn, picard, mp3tag]);

        var resolved = resolver.Resolve(
            TaggerStrategyIds.MusicBrainzPicard,
            @"C:\No existe\picard.exe");

        Assert.Same(builtIn, resolved);
    }

    [Fact]
    public void Resolve_infers_strategy_from_executable_name_when_id_is_empty()
    {
        var builtIn = new StubTaggerStrategy(TaggerStrategyIds.BuiltIn, _ => true);
        var picard = new StubTaggerStrategy(TaggerStrategyIds.MusicBrainzPicard, _ => true);
        var resolver = new TaggerStrategyResolver([builtIn, picard]);

        var resolved = resolver.Resolve(null, @"D:\Apps\MusicBrainz Picard\picard.exe");

        Assert.Same(picard, resolved);
    }

    [Fact]
    public void Resolve_is_safe_with_blank_and_unknown_configuration()
    {
        var builtIn = new StubTaggerStrategy(TaggerStrategyIds.BuiltIn, _ => true);
        var resolver = new TaggerStrategyResolver([builtIn]);

        var blank = resolver.Resolve("   ", "   ");
        var unknown = resolver.Resolve("herramienta-inexistente", @"C:\Missing\tool.exe");

        Assert.Same(builtIn, blank);
        Assert.Same(builtIn, unknown);
    }

    [Fact]
    public void Resolve_prefers_available_strategy_when_configured_id_is_unknown()
    {
        var builtIn = new StubTaggerStrategy(TaggerStrategyIds.BuiltIn, _ => true);
        var kid3 = new StubTaggerStrategy(TaggerStrategyIds.Kid3, _ => true);
        var resolver = new TaggerStrategyResolver([builtIn, kid3]);

        var resolved = resolver.Resolve("desconocida", @"C:\Tools\kid3-cli.exe");

        Assert.Same(kid3, resolved);
    }

    private sealed class StubTaggerStrategy(
        string id,
        Func<string, bool> isAvailable) : IAudioTaggerStrategy
    {
        public string Id => id;

        public string DisplayName => id;

        public bool IsAvailable(string configuredPath) => isAvailable(configuredPath);

        public Task LaunchAsync(
            string executablePath,
            string targetDirectory,
            IReadOnlyList<string> completedFiles,
            CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
