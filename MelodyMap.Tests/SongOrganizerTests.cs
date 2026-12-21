using MelodyMap.Core;

namespace MelodyMap.Tests;

public class SongOrganizerTests
{
    [Fact]
    public void GroupByLanguage_SortsByCountDescendingThenNameAscending()
    {
        var songs = new List<Song>
        {
            new() { Title = "Song 1", Artist = "Artist 1", Language = "Spanish" },
            new() { Title = "Song 2", Artist = "Artist 2", Language = "Hindi" },
            new() { Title = "Song 3", Artist = "Artist 3", Language = "Hindi" },
            new() { Title = "Song 4", Artist = "Artist 4", Language = "English" },
            new() { Title = "Song 5", Artist = "Artist 5", Language = "English" },
            new() { Title = "Song 6", Artist = "Artist 6", Language = "English" }
        };

        var summaries = SongOrganizer.SummarizeByLanguage(songs);

        Assert.Equal(3, summaries.Count);
        Assert.Equal("English", summaries[0].Name);
        Assert.Equal(3, summaries[0].Count);
        Assert.Equal(3, summaries[0].Songs.Count);

        Assert.Equal("Hindi", summaries[1].Name);
        Assert.Equal(2, summaries[1].Count);

        Assert.Equal("Spanish", summaries[2].Name);
        Assert.Equal(1, summaries[2].Count);
    }

    [Fact]
    public void GroupByArtistNationality_SortsByCountDescendingThenNameAscending()
    {
        var songs = new List<Song>
        {
            new() { Title = "Song 1", Artist = "Artist 1", ArtistNationality = "USA" },
            new() { Title = "Song 2", Artist = "Artist 2", ArtistNationality = "India" },
            new() { Title = "Song 3", Artist = "Artist 3", ArtistNationality = "India" },
            new() { Title = "Song 4", Artist = "Artist 4", ArtistNationality = "South Korea" },
            new() { Title = "Song 5", Artist = "Artist 5", ArtistNationality = "South Korea" },
            new() { Title = "Song 6", Artist = "Artist 6", ArtistNationality = "South Korea" }
        };

        var summaries = SongOrganizer.SummarizeByArtistNationality(songs);

        Assert.Equal(3, summaries.Count);
        Assert.Equal("South Korea", summaries[0].Name);
        Assert.Equal(3, summaries[0].Count);
        Assert.Equal("India", summaries[1].Name);
        Assert.Equal(2, summaries[1].Count);
        Assert.Equal("USA", summaries[2].Name);
        Assert.Equal(1, summaries[2].Count);
    }

    [Fact]
    public void GroupByLanguage_UnknownIsAlwaysLastEvenWithLargestCount()
    {
        var songs = new List<Song>
        {
            new() { Title = "Song 1", Artist = "Artist 1", Language = "Unknown" },
            new() { Title = "Song 2", Artist = "Artist 2", Language = "" },
            new() { Title = "Song 3", Artist = "Artist 3", Language = "   " },
            new() { Title = "Song 4", Artist = "Artist 4", Language = "Korean" },
            new() { Title = "Song 5", Artist = "Artist 5", Language = "Hindi" },
            new() { Title = "Song 6", Artist = "Artist 6", Language = "Hindi" }
        };

        var summaries = SongOrganizer.SummarizeByLanguage(songs);

        Assert.Equal(3, summaries.Count);
        Assert.Equal("Hindi", summaries[0].Name);
        Assert.Equal("Korean", summaries[1].Name);
        Assert.Equal("Unknown", summaries[2].Name);
        Assert.Equal(3, summaries[2].Count);
    }

    [Fact]
    public void GroupByArtistNationality_UnknownIsAlwaysLastEvenWithLargestCount()
    {
        var songs = new List<Song>
        {
            new() { Title = "Song 1", Artist = "Artist 1", ArtistNationality = "unknown" },
            new() { Title = "Song 2", Artist = "Artist 2", ArtistNationality = "" },
            new() { Title = "Song 3", Artist = "Artist 3" },
            new() { Title = "Song 4", Artist = "Artist 4", ArtistNationality = "India" }
        };

        var summaries = SongOrganizer.SummarizeByArtistNationality(songs);

        Assert.Equal(2, summaries.Count);
        Assert.Equal("India", summaries[0].Name);
        Assert.Equal(1, summaries[0].Count);
        Assert.Equal("Unknown", summaries[1].Name);
        Assert.Equal(3, summaries[1].Count);
    }

    [Fact]
    public void GroupByLanguage_BreaksCountTiesAlphabeticallyAToZ()
    {
        var songs = new List<Song>
        {
            new() { Title = "Song 1", Artist = "Artist 1", Language = "Punjabi" },
            new() { Title = "Song 2", Artist = "Artist 2", Language = "Punjabi" },
            new() { Title = "Song 3", Artist = "Artist 3", Language = "english" },
            new() { Title = "Song 4", Artist = "Artist 4", Language = "English" },
            new() { Title = "Song 5", Artist = "Artist 5", Language = "Hindi" },
            new() { Title = "Song 6", Artist = "Artist 6", Language = "Hindi" }
        };

        var summaries = SongOrganizer.SummarizeByLanguage(songs);

        Assert.Equal(3, summaries.Count);
        Assert.Equal("English", summaries[0].Name);
        Assert.Equal("Hindi", summaries[1].Name);
        Assert.Equal("Punjabi", summaries[2].Name);
        Assert.All(summaries, s => Assert.Equal(2, s.Count));
    }

    [Fact]
    public void GroupByArtistNationality_BreaksCountTiesAlphabeticallyAToZ()
    {
        var songs = new List<Song>
        {
            new() { Title = "Song 1", Artist = "Artist 1", ArtistNationality = "USA" },
            new() { Title = "Song 2", Artist = "Artist 2", ArtistNationality = "Brazil" },
            new() { Title = "Song 3", Artist = "Artist 3", ArtistNationality = "India" }
        };

        var summaries = SongOrganizer.SummarizeByArtistNationality(songs);

        Assert.Equal(["Brazil", "India", "USA"], summaries.Select(s => s.Name));
    }

    [Fact]
    public void GroupByLanguage_EmptyOrNullInput_ReturnsEmpty()
    {
        Assert.Empty(SongOrganizer.SummarizeByLanguage(new List<Song>()));
        Assert.Empty(SongOrganizer.SummarizeByLanguage(null));
    }

    [Fact]
    public void GroupByArtistNationality_EmptyOrNullInput_ReturnsEmpty()
    {
        Assert.Empty(SongOrganizer.SummarizeByArtistNationality(new List<Song>()));
        Assert.Empty(SongOrganizer.SummarizeByArtistNationality(null));
    }

    [Fact]
    public void GroupByLanguageAndNationality_ListWithNullSong_IgnoresNullSong()
    {
        var songs = new List<Song>
        {
            new() { Title = "Tere naam", Artist = "Udit Narayan", Language = "Hindi", ArtistNationality = "India" },
            null!,
            new() { Title = "Butter", Artist = "BTS", Language = "English", ArtistNationality = "South Korea" }
        };

        var languageSummaries = SongOrganizer.SummarizeByLanguage(songs);
        var nationalitySummaries = SongOrganizer.SummarizeByArtistNationality(songs);

        Assert.Equal(2, languageSummaries.Count);
        Assert.Equal(2, languageSummaries.Sum(s => s.Count));

        Assert.Equal(2, nationalitySummaries.Count);
        Assert.Equal(2, nationalitySummaries.Sum(s => s.Count));
    }

    [Fact]
    public void GroupByLanguageAndNationality_KeepsDuplicateSongs()
    {
        var songs = new List<Song>
        {
            new() { Title = "Dynamite", Artist = "BTS", Language = "Korean", ArtistNationality = "South Korea" },
            new() { Title = "Dynamite", Artist = "BTS", Language = "Korean", ArtistNationality = "South Korea" }
        };

        var languageSummaries = SongOrganizer.SummarizeByLanguage(songs);
        var nationalitySummaries = SongOrganizer.SummarizeByArtistNationality(songs);

        Assert.Single(languageSummaries);
        Assert.Equal("Korean", languageSummaries[0].Name);
        Assert.Equal(2, languageSummaries[0].Count);
        Assert.Equal(2, languageSummaries[0].Songs.Count);

        Assert.Single(nationalitySummaries);
        Assert.Equal("South Korea", nationalitySummaries[0].Name);
        Assert.Equal(2, nationalitySummaries[0].Count);
        Assert.Equal(2, nationalitySummaries[0].Songs.Count);
    }

    [Fact]
    public void GroupByLanguage_MixedCapitalizationInEitherOrder_ReturnsSameDisplayName()
    {
        var lowerFirst = new List<Song>
        {
            new() { Title = "Song 1", Artist = "Artist 1", Language = "english" },
            new() { Title = "Song 2", Artist = "Artist 2", Language = "English" }
        };

        var upperFirst = new List<Song>
        {
            new() { Title = "Song 1", Artist = "Artist 1", Language = "English" },
            new() { Title = "Song 2", Artist = "Artist 2", Language = "english" }
        };

        Assert.Equal("English", Assert.Single(SongOrganizer.SummarizeByLanguage(lowerFirst)).Name);
        Assert.Equal("English", Assert.Single(SongOrganizer.SummarizeByLanguage(upperFirst)).Name);
    }

    [Fact]
    public void GroupByLanguage_MajoritySpellingWins()
    {
        var songs = new List<Song>
        {
            new() { Title = "Song 1", Artist = "Artist 1", Language = "English" },
            new() { Title = "Song 2", Artist = "Artist 2", Language = "english" },
            new() { Title = "Song 3", Artist = "Artist 3", Language = "  english  " }
        };

        var summary = Assert.Single(SongOrganizer.SummarizeByLanguage(songs));

        Assert.Equal("english", summary.Name);
        Assert.Equal(3, summary.Count);
    }

    [Fact]
    public void GroupByLanguage_AllLowercaseInput_KeepsLowercaseSpelling()
    {
        var songs = new List<Song>
        {
            new() { Title = "Song 1", Artist = "Artist 1", Language = "hindi" },
            new() { Title = "Song 2", Artist = "Artist 2", Language = "  hindi  " }
        };

        var summary = Assert.Single(SongOrganizer.SummarizeByLanguage(songs));

        Assert.Equal("hindi", summary.Name);
        Assert.Equal(2, summary.Count);
    }
}
