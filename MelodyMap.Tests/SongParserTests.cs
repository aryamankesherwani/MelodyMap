using MelodyMap.Core;

namespace MelodyMap.Tests;

public class SongParserTests
{
    [Fact]
    public void ParsePastedList_NullOrEmptyInput_ReturnsEmptySongsAndNoProblems()
    {
        var nullResult = SongParser.ParsePastedList(null);
        var emptyResult = SongParser.ParsePastedList("");
        var whitespaceResult = SongParser.ParsePastedList("   \r\n\t\n  ");

        Assert.Empty(nullResult.Songs);
        Assert.Empty(nullResult.Problems);

        Assert.Empty(emptyResult.Songs);
        Assert.Empty(emptyResult.Problems);

        Assert.Empty(whitespaceResult.Songs);
        Assert.Empty(whitespaceResult.Problems);
    }

    [Fact]
    public void ParsePastedList_ExtraSpacesAndWindowsLineEndings_TrimsAndSkipsBlankLines()
    {
        var text = "\r\n  Tere Naam   -   Udit Narayan  \r\n\r\n   Butter - BTS   \r\n  \r\n";

        var result = SongParser.ParsePastedList(text);

        Assert.Empty(result.Problems);
        Assert.Equal(2, result.Songs.Count);
        Assert.Equal("Tere Naam", result.Songs[0].Title);
        Assert.Equal("Udit Narayan", result.Songs[0].Artist);
        Assert.Equal("Butter", result.Songs[1].Title);
        Assert.Equal("BTS", result.Songs[1].Artist);
    }

    [Fact]
    public void ParsePastedList_HyphensInTitlesAndEnEmDashes_SplitsOnLastSeparator()
    {
        var text = string.Join("\n", [
            "Spider-Man - Across the Spider-Verse - Metro Boomin",
            "Wait-A-Minute - Willow",
            "Blinding Lights \u2013 The Weeknd",
            "As It Was \u2014 Harry Styles"
        ]);

        var result = SongParser.ParsePastedList(text);

        Assert.Empty(result.Problems);
        Assert.Equal(4, result.Songs.Count);

        Assert.Equal("Spider-Man - Across the Spider-Verse", result.Songs[0].Title);
        Assert.Equal("Metro Boomin", result.Songs[0].Artist);

        Assert.Equal("Wait-A-Minute", result.Songs[1].Title);
        Assert.Equal("Willow", result.Songs[1].Artist);

        Assert.Equal("Blinding Lights", result.Songs[2].Title);
        Assert.Equal("The Weeknd", result.Songs[2].Artist);

        Assert.Equal("As It Was", result.Songs[3].Title);
        Assert.Equal("Harry Styles", result.Songs[3].Artist);
    }

    [Fact]
    public void ParsePastedList_MissingArtist_ReportsProblemWithLineNumber()
    {
        var text = "Butter - BTS\nBohemian Rhapsody - \nDynamite -\nTere Naam - Udit Narayan";

        var result = SongParser.ParsePastedList(text);

        Assert.Equal(2, result.Songs.Count);
        Assert.Equal(2, result.Problems.Count);

        Assert.Equal(2, result.Problems[0].LineNumber);
        Assert.Contains("artist", result.Problems[0].Message, StringComparison.OrdinalIgnoreCase);

        Assert.Equal(3, result.Problems[1].LineNumber);
        Assert.Contains("artist", result.Problems[1].Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ParsePastedList_MissingSeparator_ReportsProblemWithLineNumber()
    {
        var text = "Butter - BTS\nJust A Song Title\nTitle-Artist";

        var result = SongParser.ParsePastedList(text);

        Assert.Single(result.Songs);
        Assert.Equal("Butter", result.Songs[0].Title);

        Assert.Equal(2, result.Problems.Count);
        Assert.Equal(2, result.Problems[0].LineNumber);
        Assert.Contains("separator", result.Problems[0].Message, StringComparison.OrdinalIgnoreCase);

        Assert.Equal(3, result.Problems[1].LineNumber);
        Assert.Contains("separator", result.Problems[1].Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ParsePastedList_Exactly50Songs_KeepsAll50WithNoProblems()
    {
        var lines = Enumerable.Range(1, 50).Select(i => $"Song {i} - Artist {i}").ToList();
        lines.Add(""); // Trailing blank line should be skipped without triggering the limit.

        var result = SongParser.ParsePastedList(string.Join("\r\n", lines));

        Assert.Equal(50, result.Songs.Count);
        Assert.Empty(result.Problems);
        Assert.Equal("Song 50", result.Songs[49].Title);
    }

    [Fact]
    public void ParsePastedList_51Songs_KeepsFirst50AndReportsIgnoredExtraLines()
    {
        var lines = Enumerable.Range(1, 51).Select(i => $"Song {i} - Artist {i}");

        var result = SongParser.ParsePastedList(string.Join("\n", lines));

        Assert.Equal(50, result.Songs.Count);
        Assert.Equal("Song 1", result.Songs[0].Title);
        Assert.Equal("Song 50", result.Songs[49].Title);

        var problem = Assert.Single(result.Problems);
        Assert.Equal(51, problem.LineNumber);
        Assert.Contains("50", problem.Message);
        Assert.Contains("ignored", problem.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ParsePastedList_KeepsDuplicateSongs()
    {
        var text = "Dynamite - BTS\nDynamite - BTS";

        var result = SongParser.ParsePastedList(text);

        Assert.Empty(result.Problems);
        Assert.Equal(2, result.Songs.Count);
    }
}
