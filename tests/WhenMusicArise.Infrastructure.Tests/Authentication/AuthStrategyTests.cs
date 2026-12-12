using WhenMusicArise.Domain.Enums;
using WhenMusicArise.Infrastructure.Authentication;

namespace WhenMusicArise.Infrastructure.Tests.Authentication;

public sealed class AuthStrategyTests : IDisposable
{
    private readonly string _temporaryDirectory = Path.Combine(
        Path.GetTempPath(),
        "when-music-arise-tests",
        Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task Anonymous_builds_no_arguments_and_is_ready()
    {
        var strategy = new AnonymousAuthStrategy();

        Assert.Empty(strategy.BuildArguments());
        Assert.Equal(PreferredAuthMode.Anonymous, strategy.Mode);

        var validation = await strategy.ValidateAsync();

        Assert.True(validation.IsReady);
        Assert.Null(validation.ErrorMessage);
    }

    [Fact]
    public void Browser_cookies_build_the_expected_ytdlp_arguments()
    {
        var strategy = new BrowserCookiesAuthStrategy(
            BrowserCatalog.FirefoxKey,
            new FakeBrowserProbe(isRunning: false));

        var arguments = strategy.BuildArguments();

        Assert.Equal(["--cookies-from-browser", "firefox"], arguments);
        Assert.Equal(PreferredAuthMode.BrowserCookies, strategy.Mode);
    }

    [Fact]
    public async Task Browser_cookies_default_to_firefox_when_no_browser_is_configured()
    {
        var strategy = new BrowserCookiesAuthStrategy(
            browserKey: null,
            new FakeBrowserProbe(isRunning: false));

        var arguments = strategy.BuildArguments();
        var validation = await strategy.ValidateAsync();

        Assert.Equal(["--cookies-from-browser", "firefox"], arguments);
        Assert.True(validation.IsReady);
    }

    [Theory]
    [InlineData(BrowserCatalog.ChromeKey, "Chrome")]
    [InlineData(BrowserCatalog.EdgeKey, "Edge")]
    [InlineData(BrowserCatalog.BraveKey, "Brave")]
    public async Task Chromium_browsers_still_running_block_the_download(
        string browserKey,
        string displayName)
    {
        var strategy = new BrowserCookiesAuthStrategy(
            browserKey,
            new FakeBrowserProbe(isRunning: true));

        var validation = await strategy.ValidateAsync();

        Assert.False(validation.IsReady);
        Assert.NotNull(validation.ErrorMessage);
        Assert.Contains(displayName, validation.ErrorMessage, StringComparison.Ordinal);
        Assert.Contains("Firefox", validation.ErrorMessage, StringComparison.Ordinal);
        Assert.Contains("segundo plano", validation.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Firefox_is_not_blocked_by_open_browser_processes()
    {
        var strategy = new BrowserCookiesAuthStrategy(
            BrowserCatalog.FirefoxKey,
            new FakeBrowserProbe(isRunning: true));

        var validation = await strategy.ValidateAsync();

        Assert.True(validation.IsReady);
    }

    [Fact]
    public async Task Unknown_browser_is_rejected_with_configuration_guidance()
    {
        var strategy = new BrowserCookiesAuthStrategy(
            "netscape",
            new FakeBrowserProbe(isRunning: false));

        var validation = await strategy.ValidateAsync();

        Assert.False(validation.IsReady);
        Assert.NotNull(validation.ErrorMessage);
        Assert.Contains("Configuración", validation.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Cookies_file_builds_cookies_argument_and_validates_existence()
    {
        Directory.CreateDirectory(_temporaryDirectory);
        var cookiesPath = Path.Combine(_temporaryDirectory, "cookies.txt");
        await File.WriteAllTextAsync(cookiesPath, "# Netscape HTTP Cookie File");

        var strategy = new CookiesFileAuthStrategy(cookiesPath);
        var arguments = strategy.BuildArguments();
        var validation = await strategy.ValidateAsync();

        Assert.Equal(["--cookies", cookiesPath], arguments);
        Assert.True(validation.IsReady);
        Assert.Equal(PreferredAuthMode.CookiesFile, strategy.Mode);
    }

    [Fact]
    public async Task Cookies_file_missing_is_rejected_before_download()
    {
        var strategy = new CookiesFileAuthStrategy(
            Path.Combine(_temporaryDirectory, "missing-cookies.txt"));

        var validation = await strategy.ValidateAsync();

        Assert.False(validation.IsReady);
        Assert.NotNull(validation.ErrorMessage);
        Assert.Contains("cookies", validation.ErrorMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Factory_returns_the_strategy_for_each_mode()
    {
        var factory = new AuthStrategyFactory(new FakeBrowserProbe(isRunning: false));

        Assert.IsType<AnonymousAuthStrategy>(
            factory.Create(PreferredAuthMode.Anonymous, null, null));
        Assert.IsType<BrowserCookiesAuthStrategy>(
            factory.Create(PreferredAuthMode.BrowserCookies, "firefox", null));
        Assert.IsType<CookiesFileAuthStrategy>(
            factory.Create(PreferredAuthMode.CookiesFile, null, "cookies.txt"));
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_temporaryDirectory))
            {
                Directory.Delete(_temporaryDirectory, recursive: true);
            }
        }
        catch (IOException)
        {
            // La limpieza no debe ocultar el resultado de la prueba.
        }
    }

    private sealed class FakeBrowserProbe(bool isRunning) : IBrowserProcessProbe
    {
        public bool IsRunning(string browserKey) => isRunning;
    }
}
