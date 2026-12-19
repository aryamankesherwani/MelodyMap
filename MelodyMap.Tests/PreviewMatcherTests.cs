using MelodyMap.Core;

namespace MelodyMap.Tests;

public class PreviewMatcherTests
{
    private const string RealTereNaamJson = """
        {"resultCount":1,"results":[{"wrapperType":"track","kind":"song","artistName":"Udit Narayan & Alka Yagnik","trackName":"Tere Naam","collectionName":"Tere Naam (Original Motion Picture Soundtrack)","trackViewUrl":"https://music.apple.com/us/album/tere-naam/1115786101?i=1115786629&uo=4","previewUrl":"https://audio-ssl.itunes.apple.com/itunes-assets/AudioPreview211/v4/06/20/00/0620007c-0784-e9a8-dd10-483885a6a9c5/mzaf_7378000969591516864.plus.aac.p.m4a","artworkUrl100":"https://is1-ssl.mzstatic.com/image/thumb/Music124/v4/cb/8f/47/cb8f4723-8f20-1e1c-dcef-c8eb8ddf0663/8902894116473_cover.jpg/100x100bb.jpg","country":"USA"}]}
        """;

    [Fact]
    public void ChooseMatch_RealTereNaamResponse_ReturnsMatchWithAllUrlsKept()
    {
        var match = PreviewMatcher.ChooseMatch("Tere Naam", "Udit Narayan", RealTereNaamJson);

        Assert.NotNull(match);
        Assert.Equal("Tere Naam", match.TrackName);
        Assert.Equal("Udit Narayan & Alka Yagnik", match.ArtistName);
        Assert.Equal(
            "https://audio-ssl.itunes.apple.com/itunes-assets/AudioPreview211/v4/06/20/00/0620007c-0784-e9a8-dd10-483885a6a9c5/mzaf_7378000969591516864.plus.aac.p.m4a",
            match.PreviewUrl);
        Assert.Equal(
            "https://is1-ssl.mzstatic.com/image/thumb/Music124/v4/cb/8f/47/cb8f4723-8f20-1e1c-dcef-c8eb8ddf0663/8902894116473_cover.jpg/100x100bb.jpg",
            match.ArtworkUrl);
        Assert.Equal(
            "https://music.apple.com/us/album/tere-naam/1115786101?i=1115786629&uo=4",
            match.TrackViewUrl);
    }

    [Fact]
    public void ChooseMatch_ArtistListedWithTwoNames_IgnoresCaseAndExtraSpaces()
    {
        const string json = """
            {
              "resultCount": 1,
              "results": [
                {
                  "artistName": "  Udit   Narayan  &  Alka Yagnik ",
                  "trackName": "Tere   Naam (From Soundtrack)",
                  "previewUrl": "https://audio-ssl.itunes.apple.com/preview.m4a",
                  "artworkUrl100": "https://is1-ssl.mzstatic.com/art.jpg",
                  "trackViewUrl": "https://music.apple.com/us/album/tere-naam/123"
                }
              ]
            }
            """;

        var match = PreviewMatcher.ChooseMatch("  tere   naam ", "alka   yagnik", json);

        Assert.NotNull(match);
        Assert.Equal("Tere   Naam (From Soundtrack)", match.TrackName);
        Assert.Equal("Udit   Narayan  &  Alka Yagnik", match.ArtistName);
    }

    [Fact]
    public void ChooseMatch_RequestedTitleContainsResultTrackName_Matches()
    {
        const string json = """
            {
              "resultCount": 1,
              "results": [
                {
                  "artistName": "BTS",
                  "trackName": "Butter",
                  "previewUrl": "https://audio-ssl.itunes.apple.com/butter.m4a"
                }
              ]
            }
            """;

        var match = PreviewMatcher.ChooseMatch("Butter (Hotter Remix)", "bts", json);

        Assert.NotNull(match);
        Assert.Equal("Butter", match.TrackName);
    }

    [Fact]
    public void ChooseMatch_RightArtistWrongSong_ReturnsNull()
    {
        const string json = """
            {
              "resultCount": 1,
              "results": [
                {
                  "artistName": "Udit Narayan",
                  "trackName": "Pehla Nasha",
                  "previewUrl": "https://audio-ssl.itunes.apple.com/other.m4a"
                }
              ]
            }
            """;

        var match = PreviewMatcher.ChooseMatch("Tere Naam", "Udit Narayan", json);

        Assert.Null(match);
    }

    [Fact]
    public void ChooseMatch_NoPreviewUrl_ReturnsNull()
    {
        const string json = """
            {
              "resultCount": 1,
              "results": [
                {
                  "artistName": "Udit Narayan",
                  "trackName": "Tere Naam",
                  "artworkUrl100": "https://is1-ssl.mzstatic.com/art.jpg",
                  "trackViewUrl": "https://music.apple.com/us/album/tere-naam/123"
                }
              ]
            }
            """;

        var match = PreviewMatcher.ChooseMatch("Tere Naam", "Udit Narayan", json);

        Assert.Null(match);
    }

    [Fact]
    public void ChooseMatch_SeveralResultsWithMatchSecond_ReturnsSecondResult()
    {
        const string json = """
            {
              "resultCount": 2,
              "results": [
                {
                  "artistName": "Other Singer",
                  "trackName": "Tere Naam",
                  "previewUrl": "https://audio-ssl.itunes.apple.com/wrong.m4a"
                },
                {
                  "artistName": "Udit Narayan & Alka Yagnik",
                  "trackName": "Tere Naam",
                  "previewUrl": "https://audio-ssl.itunes.apple.com/right.m4a",
                  "artworkUrl100": "https://is1-ssl.mzstatic.com/right.jpg",
                  "trackViewUrl": "https://music.apple.com/us/album/right/123"
                }
              ]
            }
            """;

        var match = PreviewMatcher.ChooseMatch("Tere Naam", "Udit Narayan", json);

        Assert.NotNull(match);
        Assert.Equal("https://audio-ssl.itunes.apple.com/right.m4a", match.PreviewUrl);
    }

    [Theory]
    [InlineData("https://evil.example.com/preview.m4a")]
    [InlineData("http://audio-ssl.itunes.apple.com/preview.m4a")]
    [InlineData("https://evil-itunes.apple.com/preview.m4a")]
    [InlineData("https://itunes.apple.com.evil.com/preview.m4a")]
    [InlineData("https://evil.com@itunes.apple.com/preview.m4a")]
    public void ChooseMatch_UnsafePreviewUrl_RejectsResult(string previewUrl)
    {
        var json = $$"""
            {
              "resultCount": 1,
              "results": [
                {
                  "artistName": "Udit Narayan",
                  "trackName": "Tere Naam",
                  "previewUrl": "{{previewUrl}}",
                  "artworkUrl100": "https://is1-ssl.mzstatic.com/art.jpg",
                  "trackViewUrl": "https://music.apple.com/us/album/tere-naam/123"
                }
              ]
            }
            """;

        var match = PreviewMatcher.ChooseMatch("Tere Naam", "Udit Narayan", json);

        Assert.Null(match);
    }

    [Fact]
    public void ChooseMatch_ForeignArtworkHost_SetsOnlyArtworkNullAndKeepsMatch()
    {
        const string json = """
            {
              "resultCount": 1,
              "results": [
                {
                  "artistName": "Udit Narayan",
                  "trackName": "Tere Naam",
                  "previewUrl": "https://audio-ssl.itunes.apple.com/preview.m4a",
                  "artworkUrl100": "https://cdn.example.com/art.jpg",
                  "trackViewUrl": "https://music.apple.com/us/album/tere-naam/123"
                }
              ]
            }
            """;

        var match = PreviewMatcher.ChooseMatch("Tere Naam", "Udit Narayan", json);

        Assert.NotNull(match);
        Assert.Null(match.ArtworkUrl);
        Assert.Equal("https://audio-ssl.itunes.apple.com/preview.m4a", match.PreviewUrl);
        Assert.Equal("https://music.apple.com/us/album/tere-naam/123", match.TrackViewUrl);
    }

    [Fact]
    public void ChooseMatch_TrackViewUrlOnMusicAppleComKeptButForeignTrackViewNull()
    {
        const string json = """
            {
              "resultCount": 1,
              "results": [
                {
                  "artistName": "Udit Narayan",
                  "trackName": "Tere Naam",
                  "previewUrl": "https://audio-ssl.itunes.apple.com/preview.m4a",
                  "trackViewUrl": "https://example.com/fake"
                }
              ]
            }
            """;

        var keptMatch = PreviewMatcher.ChooseMatch("Tere Naam", "Udit Narayan", RealTereNaamJson);
        var foreignViewMatch = PreviewMatcher.ChooseMatch("Tere Naam", "Udit Narayan", json);

        Assert.NotNull(keptMatch);
        Assert.Equal(
            "https://music.apple.com/us/album/tere-naam/1115786101?i=1115786629&uo=4",
            keptMatch.TrackViewUrl);

        Assert.NotNull(foreignViewMatch);
        Assert.Null(foreignViewMatch.TrackViewUrl);
    }

    [Fact]
    public void ChooseMatch_PreviewUrlOnMusicAppleCom_Rejected()
    {
        const string json = """
            {
              "resultCount": 1,
              "results": [
                {
                  "artistName": "Udit Narayan",
                  "trackName": "Tere Naam",
                  "previewUrl": "https://music.apple.com/us/album/tere-naam/123"
                }
              ]
            }
            """;

        var match = PreviewMatcher.ChooseMatch("Tere Naam", "Udit Narayan", json);

        Assert.Null(match);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{not valid json")]
    [InlineData("[]")]
    [InlineData("\"hello\"")]
    [InlineData("42")]
    [InlineData("{}")]
    [InlineData("""{"results":"not-an-array"}""")]
    public void ChooseMatch_EmptyInvalidOrUnexpectedJson_ReturnsNull(string? json)
    {
        var match = PreviewMatcher.ChooseMatch("Tere Naam", "Udit Narayan", json);

        Assert.Null(match);
    }

    [Theory]
    [InlineData(null, "Udit Narayan")]
    [InlineData("", "Udit Narayan")]
    [InlineData("   ", "Udit Narayan")]
    [InlineData("!!!", "Udit Narayan")]
    [InlineData("Tere Naam", null)]
    [InlineData("Tere Naam", "")]
    [InlineData("Tere Naam", "   ")]
    [InlineData("Tere Naam", "& - .")]
    public void ChooseMatch_BlankOrPunctuationOnlyTitleOrArtist_ReturnsNull(string? title, string? artist)
    {
        var match = PreviewMatcher.ChooseMatch(title, artist, RealTereNaamJson);

        Assert.Null(match);
    }

    [Fact]
    public void ChooseMatch_ArtistPartialWord_DoesNotMatch()
    {
        const string json = """
            {
              "resultCount": 1,
              "results": [
                {
                  "artistName": "Infected Mushroom",
                  "trackName": "Becoming Insane",
                  "previewUrl": "https://audio-ssl.itunes.apple.com/preview.m4a"
                }
              ]
            }
            """;

        var match = PreviewMatcher.ChooseMatch("Becoming Insane", "NF", json);

        Assert.Null(match);
    }

    [Fact]
    public void ChooseMatch_TitlePartialWord_DoesNotMatch()
    {
        const string json = """
            {
              "resultCount": 1,
              "results": [
                {
                  "artistName": "NF",
                  "trackName": "Researching",
                  "previewUrl": "https://audio-ssl.itunes.apple.com/preview.m4a"
                }
              ]
            }
            """;

        var match = PreviewMatcher.ChooseMatch("Search", "NF", json);

        Assert.Null(match);
    }

    [Fact]
    public void ChooseMatch_TitleWithSoundtrackSuffixAndArtistWithCoArtist_Matches()
    {
        const string json = """
            {
              "resultCount": 1,
              "results": [
                {
                  "artistName": "Udit Narayan & Alka Yagnik",
                  "trackName": "Tere Naam (Original Motion Picture Soundtrack)",
                  "previewUrl": "https://audio-ssl.itunes.apple.com/preview.m4a"
                }
              ]
            }
            """;

        var match = PreviewMatcher.ChooseMatch("Tere Naam", "Udit Narayan", json);

        Assert.NotNull(match);
        Assert.Equal("Tere Naam (Original Motion Picture Soundtrack)", match.TrackName);
        Assert.Equal("Udit Narayan & Alka Yagnik", match.ArtistName);
    }

    [Fact]
    public void ChooseMatch_CasingAndPunctuationDifferences_Matches()
    {
        const string json = """
            {
              "resultCount": 1,
              "results": [
                {
                  "artistName": "Udit, Narayan! (Live)",
                  "trackName": "Tere-Naam...",
                  "previewUrl": "https://audio-ssl.itunes.apple.com/preview.m4a"
                }
              ]
            }
            """;

        var match = PreviewMatcher.ChooseMatch("TERE: naam?", "udit narayan", json);

        Assert.NotNull(match);
    }

    [Fact]
    public void ChooseMatch_HindiScriptTitle_MatchesItselfAndDoesNotMatchDifferentTitleSharingFirstLetter()
    {
        const string json = """
            {
              "resultCount": 2,
              "results": [
                {
                  "artistName": "Udit Narayan",
                  "trackName": "किताब",
                  "previewUrl": "https://audio-ssl.itunes.apple.com/kitab.m4a"
                },
                {
                  "artistName": "Udit Narayan",
                  "trackName": "तेरे नाम",
                  "previewUrl": "https://audio-ssl.itunes.apple.com/tere-naam.m4a"
                }
              ]
            }
            """;

        var sameHindiMatch = PreviewMatcher.ChooseMatch("तेरे नाम", "Udit Narayan", json);
        var differentHindiMatch = PreviewMatcher.ChooseMatch("कमल", "Udit Narayan", json);
        var firstLetterOnlyMatch = PreviewMatcher.ChooseMatch("क", "Udit Narayan", json);

        Assert.NotNull(sameHindiMatch);
        Assert.Equal("तेरे नाम", sameHindiMatch.TrackName);
        Assert.Null(differentHindiMatch);
        Assert.Null(firstLetterOnlyMatch);
    }

    [Fact]
    public void ChooseMatch_KoreanScriptTitle_MatchesItself()
    {
        const string json = """
            {
              "resultCount": 1,
              "results": [
                {
                  "artistName": "아이유 (IU)",
                  "trackName": "밤편지",
                  "previewUrl": "https://audio-ssl.itunes.apple.com/korean.m4a"
                }
              ]
            }
            """;

        var match = PreviewMatcher.ChooseMatch("밤편지", "아이유", json);

        Assert.NotNull(match);
        Assert.Equal("밤편지", match.TrackName);
    }

    [Fact]
    public void ChooseMatch_PreviewUrlWithNonDefaultPort8443_Rejected()
    {
        const string json = """
            {
              "resultCount": 1,
              "results": [
                {
                  "artistName": "Udit Narayan",
                  "trackName": "Tere Naam",
                  "previewUrl": "https://audio-ssl.itunes.apple.com:8443/preview.m4a",
                  "artworkUrl100": "https://is1-ssl.mzstatic.com/art.jpg",
                  "trackViewUrl": "https://music.apple.com/us/album/tere-naam/123"
                }
              ]
            }
            """;

        var match = PreviewMatcher.ChooseMatch("Tere Naam", "Udit Narayan", json);

        Assert.Null(match);
    }
}
