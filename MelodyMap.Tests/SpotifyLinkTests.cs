using MelodyMap.Core;

namespace MelodyMap.Tests;

public class SpotifyLinkTests
{
    [Fact]
    public void BuildSearchUrl_TitleAndArtistWithSpaces_EncodesSpaces()
    {
        var url = SpotifyLink.BuildSearchUrl("Tere Naam", "Udit Narayan");

        Assert.Equal("https://open.spotify.com/search/Tere%20Naam%20Udit%20Narayan", url);
    }

    [Fact]
    public void BuildSearchUrl_ContainsAmpersand_EncodesAmpersand()
    {
        var url = SpotifyLink.BuildSearchUrl("Rock & Roll", "Udit Narayan & Alka Yagnik");

        Assert.Equal(
            "https://open.spotify.com/search/Rock%20%26%20Roll%20Udit%20Narayan%20%26%20Alka%20Yagnik",
            url);
    }

    [Fact]
    public void BuildSearchUrl_NonLatinCharacters_PercentEncodesUtf8()
    {
        var url = SpotifyLink.BuildSearchUrl("तेरे नाम", "BTS 버터");

        Assert.NotNull(url);
        Assert.StartsWith("https://open.spotify.com/search/", url);
        Assert.Equal("तेरे नाम BTS 버터", Uri.UnescapeDataString(url["https://open.spotify.com/search/".Length..]));
        Assert.DoesNotContain("तेरे", url);
        Assert.DoesNotContain("버터", url);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", "")]
    [InlineData("   ", "   ")]
    public void BuildSearchUrl_BothBlank_ReturnsNull(string? title, string? artist)
    {
        var url = SpotifyLink.BuildSearchUrl(title, artist);

        Assert.Null(url);
    }

    [Fact]
    public void BuildSearchUrl_OnlyTitleOrOnlyArtist_OmitsExtraSpace()
    {
        Assert.Equal("https://open.spotify.com/search/Tere%20Naam", SpotifyLink.BuildSearchUrl("  Tere Naam  ", " "));
        Assert.Equal("https://open.spotify.com/search/Udit%20Narayan", SpotifyLink.BuildSearchUrl(null, "  Udit Narayan "));
    }
}
