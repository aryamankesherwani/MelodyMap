using MelodyMap.Core;

namespace MelodyMap.Tests;

public class CsvSongReaderTests
{
    [Fact]
    public void Read_NullOrEmptyFile_ReturnsNoSongsAndReportsProblem()
    {
        var nullResult = CsvSongReader.Read(null);
        var emptyResult = CsvSongReader.Read("");
        var blankLinesResult = CsvSongReader.Read("  \r\n\r\n  ");

        Assert.Empty(nullResult.Songs);
        Assert.Single(nullResult.Problems);

        Assert.Empty(emptyResult.Songs);
        Assert.Single(emptyResult.Problems);

        Assert.Empty(blankLinesResult.Songs);
        Assert.Single(blankLinesResult.Problems);
    }

    [Fact]
    public void Read_MissingHeader_ReturnsNoSongsAndReportsHeaderProblem()
    {
        var noHeaderCsv = "Tere Naam,Udit Narayan\nButter,BTS";
        var missingArtistHeaderCsv = "Title,Language\nTere Naam,Hindi";

        var noHeaderResult = CsvSongReader.Read(noHeaderCsv);
        var missingArtistResult = CsvSongReader.Read(missingArtistHeaderCsv);

        Assert.Empty(noHeaderResult.Songs);
        var noHeaderProblem = Assert.Single(noHeaderResult.Problems);
        Assert.Equal(1, noHeaderProblem.LineNumber);
        Assert.Contains("Title", noHeaderProblem.Message);
        Assert.Contains("Artist", noHeaderProblem.Message);

        Assert.Empty(missingArtistResult.Songs);
        var missingArtistProblem = Assert.Single(missingArtistResult.Problems);
        Assert.Equal(1, missingArtistProblem.LineNumber);
        Assert.Contains("Artist", missingArtistProblem.Message);
    }

    [Fact]
    public void Read_AnyCapitalizationAndColumnOrder_ParsesRequiredAndOptionalColumns()
    {
        var csv = string.Join("\r\n", [
            "  artistnationality , ARTIST , language , title ",
            " India ,  Udit Narayan , Hindi ,  Tere Naam ",
            " , BTS , , Butter "
        ]);

        var result = CsvSongReader.Read(csv);

        Assert.Empty(result.Problems);
        Assert.Equal(2, result.Songs.Count);

        Assert.Equal("Tere Naam", result.Songs[0].Title);
        Assert.Equal("Udit Narayan", result.Songs[0].Artist);
        Assert.Equal("Hindi", result.Songs[0].Language);
        Assert.Equal("India", result.Songs[0].ArtistNationality);

        Assert.Equal("Butter", result.Songs[1].Title);
        Assert.Equal("BTS", result.Songs[1].Artist);
        Assert.Equal("Unknown", result.Songs[1].Language);
        Assert.Equal("Unknown", result.Songs[1].ArtistNationality);
    }

    [Fact]
    public void Read_QuotedCommasAndEscapedQuotes_ParsesFieldsIntact()
    {
        var csv = string.Join("\r\n", [
            "Title,Artist",
            "\"Hello, World\",\"Tyler, The Creator\"",
            "\"Song \"\"Remix\"\"\",Artist Name"
        ]);

        var result = CsvSongReader.Read(csv);

        Assert.Empty(result.Problems);
        Assert.Equal(2, result.Songs.Count);

        Assert.Equal("Hello, World", result.Songs[0].Title);
        Assert.Equal("Tyler, The Creator", result.Songs[0].Artist);

        Assert.Equal("Song \"Remix\"", result.Songs[1].Title);
        Assert.Equal("Artist Name", result.Songs[1].Artist);
    }

    [Fact]
    public void Read_BlankRowsAndMissingTitleOrArtist_SkipsBlankRowsAndReportsRowNumbers()
    {
        var csv = string.Join("\n", [
            "Title,Artist,Language",
            "",
            "Tere Naam,Udit Narayan,Hindi",
            ",BTS,Korean",
            "Dynamite,,Korean",
            "   ,   ,   ",
            "Big Dawgs,Hanumankind,English"
        ]);

        var result = CsvSongReader.Read(csv);

        Assert.Equal(2, result.Songs.Count);
        Assert.Equal("Tere Naam", result.Songs[0].Title);
        Assert.Equal("Big Dawgs", result.Songs[1].Title);

        Assert.Equal(2, result.Problems.Count);
        Assert.Equal(4, result.Problems[0].LineNumber);
        Assert.Contains("Title", result.Problems[0].Message, StringComparison.OrdinalIgnoreCase);

        Assert.Equal(5, result.Problems[1].LineNumber);
        Assert.Contains("Artist", result.Problems[1].Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Read_KeepsDuplicateSongs()
    {
        var csv = "Title,Artist\nDynamite,BTS\nDynamite,BTS";

        var result = CsvSongReader.Read(csv);

        Assert.Empty(result.Problems);
        Assert.Equal(2, result.Songs.Count);
    }
}
