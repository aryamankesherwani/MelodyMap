using MelodyMap.Core;

namespace MelodyMap.Tests;

public class PlaylistProcessorTests
{
    private const string DatasetJson = """
        [
          { "Title": "Tere Naam", "Artist": "Udit Narayan", "Language": "Hindi", "ArtistNationality": "India" },
          { "Title": "Big Dawgs", "Artist": "Hanumankind", "Language": "English", "ArtistNationality": "India" },
          { "Title": "Despacito", "Artist": "Luis Fonsi", "Language": "Spanish", "ArtistNationality": "Puerto Rico" },
          { "Title": "Dynamite", "Artist": "BTS", "Language": "English", "ArtistNationality": "South Korea" },
          { "Title": "The Search", "Artist": "NF", "Language": "English", "ArtistNationality": "USA" },
          { "Title": "Cheques", "Artist": "Shubh", "Language": "Punjabi", "ArtistNationality": "India" },
          { "Title": "Tere Ho Ke Rahenge", "Artist": "Arijit Singh", "Language": "Hindi", "ArtistNationality": "India" },
          { "Title": "Arz Kiya Hai", "Artist": "Anuv Jain", "Language": "Hindi", "ArtistNationality": "India" }
        ]
        """;

    [Fact]
    public void FromPastedText_ValidInput_RunsFullPipelineAndBuildsSummaries()
    {
        var dataset = SongDataset.LoadFromJson(DatasetJson).Songs;
        var pasted = """
            Tere Naam - Udit Narayan
            Dynamite - BTS
            Unknown Song - Mystery Artist
            """;

        var result = PlaylistProcessor.FromPastedText(pasted, dataset);

        Assert.Empty(result.Problems);
        Assert.Equal(3, result.Songs.Count);
        Assert.Equal(1, result.UnknownCount);

        Assert.Equal("Hindi", result.Songs[0].Language);
        Assert.Equal("dataset", result.Songs[0].Source);
        Assert.Equal("high", result.Songs[0].Confidence);

        Assert.Equal("English", result.Songs[1].Language);
        Assert.Equal("South Korea", result.Songs[1].ArtistNationality);

        Assert.Equal("Unknown", result.Songs[2].Language);
        Assert.Equal("Unknown", result.Songs[2].ArtistNationality);

        // Unknown summary must always be sorted last.
        Assert.Equal(["English", "Hindi", "Unknown"], result.LanguageSummaries.Select(s => s.Name).ToList());
        Assert.Equal(["India", "South Korea", "Unknown"], result.ArtistNationalitySummaries.Select(s => s.Name).ToList());
    }

    [Fact]
    public void FromCsvText_ValidInput_RunsFullPipelineAndPreservesUserLabels()
    {
        var dataset = SongDataset.LoadFromJson(DatasetJson).Songs;
        var csv = """
            Title,Artist,Language,ArtistNationality
            Tere Naam,Udit Narayan,Hindi,
            Dynamite,BTS,,
            Mystery Song,Unknown Artist,,
            """;

        var result = PlaylistProcessor.FromCsvText(csv, dataset);

        Assert.Empty(result.Problems);
        Assert.Equal(3, result.Songs.Count);
        Assert.Equal(1, result.UnknownCount);

        // User-provided Language keeps Source "user" while missing nationality is filled from dataset.
        Assert.Equal("Hindi", result.Songs[0].Language);
        Assert.Equal("India", result.Songs[0].ArtistNationality);
        Assert.Equal("user", result.Songs[0].Source);

        // Empty CSV label columns are filled from the dataset.
        Assert.Equal("English", result.Songs[1].Language);
        Assert.Equal("South Korea", result.Songs[1].ArtistNationality);
        Assert.Equal("dataset", result.Songs[1].Source);

        Assert.Equal(["English", "Hindi", "Unknown"], result.LanguageSummaries.Select(s => s.Name).ToList());
        Assert.Equal(["India", "South Korea", "Unknown"], result.ArtistNationalitySummaries.Select(s => s.Name).ToList());
    }

    [Fact]
    public void FromPastedTextAndCsv_NullDataset_LeavesUnlabelledSongsUnknown()
    {
        var pastedResult = PlaylistProcessor.FromPastedText("Tere Naam - Udit Narayan\nDynamite - BTS", null);
        var csvResult = PlaylistProcessor.FromCsvText("Title,Artist\nTere Naam,Udit Narayan\nDynamite,BTS", null);

        Assert.Equal(2, pastedResult.Songs.Count);
        Assert.Equal(2, pastedResult.UnknownCount);
        Assert.Empty(pastedResult.Problems);
        Assert.Equal("Unknown", Assert.Single(pastedResult.LanguageSummaries).Name);
        Assert.Equal(2, Assert.Single(pastedResult.LanguageSummaries).Count);

        Assert.Equal(2, csvResult.Songs.Count);
        Assert.Equal(2, csvResult.UnknownCount);
        Assert.Empty(csvResult.Problems);
        Assert.Equal("Unknown", Assert.Single(csvResult.ArtistNationalitySummaries).Name);
    }

    [Fact]
    public void FromPastedTextAndCsv_InputWithProblems_StillReturnsPartialResults()
    {
        var dataset = SongDataset.LoadFromJson(DatasetJson).Songs;

        var pasted = """
            Tere Naam - Udit Narayan
            bad line without separator
            Dynamite - BTS
            """;
        var pastedResult = PlaylistProcessor.FromPastedText(pasted, dataset);

        Assert.Equal(2, pastedResult.Songs.Count);
        Assert.Single(pastedResult.Problems);
        Assert.Equal(0, pastedResult.UnknownCount);

        var csv = """
            Title,Artist
            Tere Naam,Udit Narayan
            Only Title,
            Dynamite,BTS
            """;
        var csvResult = PlaylistProcessor.FromCsvText(csv, dataset);

        Assert.Equal(2, csvResult.Songs.Count);
        Assert.Single(csvResult.Problems);
        Assert.Equal(0, csvResult.UnknownCount);
    }

    [Fact]
    public void UnknownCount_CountsOnlySongsWhereBothFieldsAreUnknown()
    {
        var csv = """
            Title,Artist,Language,ArtistNationality
            Both Unknown,Artist A,,
            Explicit Unknown,Artist B,unknown,UNKNOWN
            Only Language Known,Artist C,Hindi,
            Only Nationality Known,Artist D,,India
            Both Known,Artist E,English,USA
            """;

        var result = PlaylistProcessor.FromCsvText(csv, dataset: null);

        Assert.Equal(5, result.Songs.Count);
        Assert.Equal(2, result.UnknownCount);
    }

    [Fact]
    public void GetSongsByArtist_IgnoresCaseAndExtraSpaces_AndNeverReturnsNull()
    {
        var songs = new List<Song>
        {
            new() { Title = "Tere Ho Ke Rahenge", Artist = "Arijit Singh" },
            new() { Title = "Kesariya", Artist = "  arijit   SINGH " },
            new() { Title = "Dynamite", Artist = "BTS" }
        };

        var matches = PlaylistProcessor.GetSongsByArtist(songs, "ARIJIT   singh");
        var missing = PlaylistProcessor.GetSongsByArtist(songs, "Nobody");
        var nullSongs = PlaylistProcessor.GetSongsByArtist(null, "BTS");
        var blankArtist = PlaylistProcessor.GetSongsByArtist(songs, "   ");

        Assert.Equal(2, matches.Count);
        Assert.Contains(matches, s => s.Title == "Tere Ho Ke Rahenge");
        Assert.Contains(matches, s => s.Title == "Kesariya");

        Assert.NotNull(missing);
        Assert.Empty(missing);

        Assert.NotNull(nullSongs);
        Assert.Empty(nullSongs);

        Assert.NotNull(blankArtist);
        Assert.Empty(blankArtist);
    }

    [Fact]
    public void SampleData_ProcessedWithDataset_ProducesEightKnownAndTwoUnknown()
    {
        var dataset = SongDataset.LoadFromJson(DatasetJson).Songs;

        var result = PlaylistProcessor.FromPastedText(SampleData.PastedPlaylist, dataset);

        Assert.Empty(result.Problems);
        Assert.Equal(10, result.Songs.Count);
        Assert.Equal(2, result.UnknownCount);
        Assert.Equal(8, result.Songs.Count - result.UnknownCount);

        var unknownTitles = result.Songs
            .Where(s => s.Language == "Unknown" && s.ArtistNationality == "Unknown")
            .Select(s => s.Title)
            .ToList();

        Assert.Equal(["Kesariya", "Gangnam Style"], unknownTitles);
    }
}
