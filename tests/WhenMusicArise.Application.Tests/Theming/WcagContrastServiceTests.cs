using WhenMusicArise.Application.Theming;

namespace WhenMusicArise.Application.Tests.Theming;

public sealed class WcagContrastServiceTests
{
    [Fact]
    public void CalculateContrastRatio_white_over_black_is_21_to_1()
    {
        var ratio = WcagContrastService.CalculateContrastRatio("#FFFFFF", "#000000");

        Assert.Equal(21d, ratio, precision: 6);
    }

    [Fact]
    public void CalculateContrastRatio_identical_colors_is_1_to_1()
    {
        Assert.Equal(
            1d,
            WcagContrastService.CalculateContrastRatio("#7C5CFF", "#7C5CFF"),
            precision: 6);
    }

    [Fact]
    public void CalculateContrastRatio_is_symmetric()
    {
        var first = WcagContrastService.CalculateContrastRatio("#F8F8F2", "#282A36");
        var second = WcagContrastService.CalculateContrastRatio("#282A36", "#F8F8F2");

        Assert.Equal(first, second, precision: 6);
    }

    [Theory]
    [InlineData("#777777", "#888888")]
    [InlineData("#FFFFFF", "#F0F0F0")]
    [InlineData("#00FF00", "#FFFF00")]
    public void MeetsWcagAa_detects_unreadable_combinations(string foreground, string background)
    {
        Assert.True(WcagContrastService.TryCalculateContrastRatio(foreground, background, out var ratio));
        Assert.True(ratio < WcagContrastService.MinimumNormalTextRatio);
        Assert.False(WcagContrastService.MeetsWcagAa(foreground, background));
    }

    [Theory]
    [InlineData("#F8F8F2", "#282A36")]
    [InlineData("#000000", "#FFFFFF")]
    [InlineData("#18202B", "#F4F6FB")]
    public void MeetsWcagAa_accepts_readable_combinations(string foreground, string background)
    {
        Assert.True(WcagContrastService.MeetsWcagAa(foreground, background));
    }

    [Fact]
    public void GetBestTextColorHex_returns_black_for_light_backgrounds()
    {
        Assert.Equal("#000000", WcagContrastService.GetBestTextColorHex("#F4F6FB"));
        Assert.Equal("#000000", WcagContrastService.GetBestTextColorHex("#FFD54F"));
    }

    [Fact]
    public void GetBestTextColorHex_returns_white_for_dark_backgrounds()
    {
        Assert.Equal("#FFFFFF", WcagContrastService.GetBestTextColorHex("#282A36"));
        Assert.Equal("#FFFFFF", WcagContrastService.GetBestTextColorHex("#2563EB"));
    }

    [Fact]
    public void GetBestTextColorHex_always_meets_normal_text_contrast()
    {
        var backgrounds = new[]
        {
            "#000000", "#FFFFFF", "#7C5CFF", "#FF79C6", "#00E5FF", "#808080", "#FFFF00", "#FF0000"
        };

        foreach (var background in backgrounds)
        {
            var text = WcagContrastService.GetBestTextColorHex(background);
            Assert.True(WcagContrastService.MeetsWcagAa(text, background));
        }
    }

    [Fact]
    public void EnsureAccessibleTextColor_preserves_compliant_text()
    {
        Assert.Equal(
            "#F8F8F2",
            WcagContrastService.EnsureAccessibleTextColor("#F8F8F2", "#282A36"));
    }

    [Fact]
    public void EnsureAccessibleTextColor_corrects_low_contrast_text()
    {
        var corrected = WcagContrastService.EnsureAccessibleTextColor("#777777", "#888888");

        Assert.True(WcagContrastService.MeetsWcagAa(corrected, "#888888"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("#GGGGGG")]
    [InlineData("#12345")]
    [InlineData("azul")]
    public void TryCalculateContrastRatio_rejects_invalid_hex_values(string value)
    {
        Assert.False(WcagContrastService.TryCalculateContrastRatio(value, "#FFFFFF", out var ratio));
        Assert.Equal(0d, ratio);
    }

    [Fact]
    public void HexColor_parses_short_notation()
    {
        Assert.True(HexColor.TryParse("#0f8", out var color));
        Assert.Equal("#00FF88", color.ToHex());
    }
}
