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

    [Fact]
    public void Read_Exactly100Rows_KeepsAll100SongsWithNoProblems()
    {
        var lines = new List<string> { "Title,Artist" };
        lines.AddRange(Enumerable.Range(1, 100).Select(i => $"Song {i},Artist {i}"));
        lines.Add(""); // Trailing blank row should not trigger the cap.

        var result = CsvSongReader.Read(string.Join("\n", lines));

        Assert.Equal(100, result.Songs.Count);
        Assert.Empty(result.Problems);
        Assert.Equal("Song 100", result.Songs[99].Title);
    }

    [Fact]
    public void Read_101Rows_KeepsFirst100SongsAndReportsOneIgnoredRow()
    {
        var lines = new List<string> { "Title,Artist" };
        lines.AddRange(Enumerable.Range(1, 101).Select(i => $"Song {i},Artist {i}"));
        lines.Add("   ,   "); // Blank rows should not count as ignored non-blank rows.

        var result = CsvSongReader.Read(string.Join("\n", lines));

        Assert.Equal(100, result.Songs.Count);
        Assert.Equal("Song 100", result.Songs[99].Title);

        var problem = Assert.Single(result.Problems);
        Assert.Equal(102, problem.LineNumber);
        Assert.Contains("100", problem.Message);
        Assert.Contains("1 extra non-blank row was ignored", problem.Message);
    }

    [Fact]
    public void Read_BadRowsDoNotCountToward100SongCap()
    {
        var lines = new List<string>
        {
            "Title,Artist",
            ",Missing Title Artist",
            "Missing Artist,"
        };
        lines.AddRange(Enumerable.Range(1, 100).Select(i => $"Song {i},Artist {i}"));

        var result = CsvSongReader.Read(string.Join("\n", lines));

        Assert.Equal(100, result.Songs.Count);
        Assert.Equal("Song 1", result.Songs[0].Title);
        Assert.Equal("Song 100", result.Songs[99].Title);

        Assert.Equal(2, result.Problems.Count);
        Assert.Equal(2, result.Problems[0].LineNumber);
        Assert.Equal(3, result.Problems[1].LineNumber);
    }

    [Fact]
    public void Read_RowWithLabels_SetsSourceUserAndConfidenceHigh()
    {
        var csv = "Title,Artist,Language,ArtistNationality\nTere Naam,Udit Narayan,Hindi,India";

        var result = CsvSongReader.Read(csv);

        Assert.Empty(result.Problems);
        var song = Assert.Single(result.Songs);
        Assert.Equal("Hindi", song.Language);
        Assert.Equal("India", song.ArtistNationality);
        Assert.Equal("user", song.Source);
        Assert.Equal("high", song.Confidence);
    }

    [Fact]
    public void Read_RowWithoutLabels_LeavesSourceAndConfidenceAtDefaults()
    {
        var csv = string.Join("\n", [
            "Title,Artist,Language,ArtistNationality",
            "Butter,BTS,,",
            "Dynamite,BTS,   ,   "
        ]);
        var noLabelColumnsCsv = "Title,Artist\nPermission to Dance,BTS";

        var blankLabelsResult = CsvSongReader.Read(csv);
        var noLabelColumnsResult = CsvSongReader.Read(noLabelColumnsCsv);

        Assert.Empty(blankLabelsResult.Problems);
        Assert.Equal(2, blankLabelsResult.Songs.Count);
        Assert.All(blankLabelsResult.Songs, song =>
        {
            Assert.Equal("Unknown", song.Language);
            Assert.Equal("Unknown", song.ArtistNationality);
            Assert.Equal("", song.Source);
            Assert.Equal("unknown", song.Confidence);
        });

        Assert.Empty(noLabelColumnsResult.Problems);
        var noColSong = Assert.Single(noLabelColumnsResult.Songs);
        Assert.Equal("Unknown", noColSong.Language);
        Assert.Equal("Unknown", noColSong.ArtistNationality);
        Assert.Equal("", noColSong.Source);
        Assert.Equal("unknown", noColSong.Confidence);
    }

    [Fact]
    public void Read_RowWithOnlyOneLabelFilled_SetsSourceUserAndKeepsBlankFieldUnknown()
    {
        var csv = string.Join("\n", [
            "Title,Artist,Language,ArtistNationality",
            "Tere Naam,Udit Narayan,Hindi,",
            "Butter,BTS,,South Korea"
        ]);

        var result = CsvSongReader.Read(csv);

        Assert.Empty(result.Problems);
        Assert.Equal(2, result.Songs.Count);

        Assert.Equal("Hindi", result.Songs[0].Language);
        Assert.Equal("Unknown", result.Songs[0].ArtistNationality);
        Assert.Equal("user", result.Songs[0].Source);
        Assert.Equal("high", result.Songs[0].Confidence);

        Assert.Equal("Unknown", result.Songs[1].Language);
        Assert.Equal("South Korea", result.Songs[1].ArtistNationality);
        Assert.Equal("user", result.Songs[1].Source);
        Assert.Equal("high", result.Songs[1].Confidence);
    }

    [Fact]
    public void Read_UnknownLabelsIgnoringCaseAndSpaces_LeavesSourceAndConfidenceAtDefaults()
    {
        var csv = string.Join("\n", [
            "Title,Artist,Language,ArtistNationality",
            "Butter,BTS,unknown,  UNKNOWN  ",
            "Dynamite,BTS,  UNKNOWN  ,"
        ]);

        var result = CsvSongReader.Read(csv);

        Assert.Empty(result.Problems);
        Assert.Equal(2, result.Songs.Count);
        Assert.All(result.Songs, song =>
        {
            Assert.Equal("Unknown", song.Language);
            Assert.Equal("Unknown", song.ArtistNationality);
            Assert.Equal("", song.Source);
            Assert.Equal("unknown", song.Confidence);
        });
    }

    [Fact]
    public void Read_OneRealLabelAndOneUnknown_SetsSourceUserAndKeepsUnknown()
    {
        var csv = string.Join("\n", [
            "Title,Artist,Language,ArtistNationality",
            "Tere Naam,Udit Narayan,Hindi,  unknown  ",
            "Butter,BTS,UNKNOWN,South Korea"
        ]);

        var result = CsvSongReader.Read(csv);

        Assert.Empty(result.Problems);
        Assert.Equal(2, result.Songs.Count);

        Assert.Equal("Hindi", result.Songs[0].Language);
        Assert.Equal("Unknown", result.Songs[0].ArtistNationality);
        Assert.Equal("user", result.Songs[0].Source);
        Assert.Equal("high", result.Songs[0].Confidence);

        Assert.Equal("Unknown", result.Songs[1].Language);
        Assert.Equal("South Korea", result.Songs[1].ArtistNationality);
        Assert.Equal("user", result.Songs[1].Source);
        Assert.Equal("high", result.Songs[1].Confidence);
    }

    [Fact]
    public void Read_UnclosedQuote_ReportsLineNumberSkipsOnlyThatRowAndKeepsOtherRows()
    {
        var csv = string.Join("\r\n", [
            "Title,Artist",
            "Tere Naam,Udit Narayan",
            "\"Unclosed Song,Adele",
            "Butter,BTS"
        ]);

        var result = CsvSongReader.Read(csv);

        Assert.Equal(2, result.Songs.Count);
        Assert.Equal("Tere Naam", result.Songs[0].Title);
        Assert.Equal("Udit Narayan", result.Songs[0].Artist);
        Assert.Equal("Butter", result.Songs[1].Title);
        Assert.Equal("BTS", result.Songs[1].Artist);

        var problem = Assert.Single(result.Problems);
        Assert.Equal(3, problem.LineNumber);
        Assert.Contains("unclosed quote", problem.Message, StringComparison.OrdinalIgnoreCase);
    }
}
