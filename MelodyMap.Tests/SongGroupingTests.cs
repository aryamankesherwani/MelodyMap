using MelodyMap.Core;

namespace MelodyMap.Tests;

public class SongGroupingTests
{
    [Fact]
    public void Song_DefaultsToUnknownClassification()
    {
        var song = new Song();

        Assert.Equal("", song.Title);
        Assert.Equal("", song.Artist);
        Assert.Equal("Unknown", song.Language);
        Assert.Equal("Unknown", song.ArtistNationality);
        Assert.Equal("", song.Source);
        Assert.Equal("unknown", song.Confidence);
    }

    [Fact]
    public void GroupByLanguage_GroupsSampleSongs()
    {
        var songs = new List<Song>
        {
            new() { Title = "Tere naam", Artist = "Udit Narayan", Language = "Hindi", ArtistNationality = "India" },
            new() { Title = "Big Dawgs", Artist = "Hanumankind", Language = "English", ArtistNationality = "India" },
            new() { Title = "Arz Kiya hai", Artist = "Anuv Jain", Language = "Hindi", ArtistNationality = "India" }
        };

        var groups = SongGrouping.GroupByLanguage(songs).ToList();

        Assert.Equal(2, groups.Count);
        Assert.Equal(2, groups.Single(g => g.Key == "Hindi").Count());
        Assert.Single(groups.Single(g => g.Key == "English"));
    }

    [Fact]
    public void GroupByLanguage_EmptyOrNullInput_ReturnsEmpty()
    {
        Assert.Empty(SongGrouping.GroupByLanguage(new List<Song>()));
        Assert.Empty(SongGrouping.GroupByLanguage(null));
    }

    [Fact]
    public void GroupByLanguage_IgnoresCapitalizationAndExtraSpaces()
    {
        var songs = new List<Song>
        {
            new() { Title = "Song A", Artist = "Artist A", Language = "Hindi" },
            new() { Title = "Song B", Artist = "Artist B", Language = "  hindi  " },
            new() { Title = "Song C", Artist = "Artist C", Language = "HINDI" }
        };

        var groups = SongGrouping.GroupByLanguage(songs).ToList();

        Assert.Single(groups);
        Assert.Equal(3, groups[0].Count());
    }

    [Fact]
    public void GroupByLanguage_MissingValues_GroupUnderUnknown()
    {
        var songs = new List<Song>
        {
            new() { Title = "Song A", Artist = "Artist A", Language = "" },
            new() { Title = "Song B", Artist = "Artist B", Language = "   " },
            new() { Title = "Song C", Artist = "Artist C" }
        };

        var groups = SongGrouping.GroupByLanguage(songs).ToList();

        Assert.Single(groups);
        Assert.Equal("Unknown", groups[0].Key);
        Assert.Equal(3, groups[0].Count());
    }

    [Fact]
    public void GroupByLanguage_KeepsDuplicateSongsInGroup()
    {
        var songs = new List<Song>
        {
            new() { Title = "Dynamite", Artist = "BTS", Language = "Korean" },
            new() { Title = "Dynamite", Artist = "BTS", Language = "Korean" }
        };

        var groups = SongGrouping.GroupByLanguage(songs).ToList();

        Assert.Single(groups);
        Assert.Equal("Korean", groups[0].Key);
        Assert.Equal(2, groups[0].Count());
    }

    [Fact]
    public void GroupByArtistNationality_IgnoresCapitalizationExtraSpacesAndMissingValues()
    {
        var songs = new List<Song>
        {
            new() { Title = "Dynamite", Artist = "BTS", ArtistNationality = "South Korea" },
            new() { Title = "Butter", Artist = "BTS", ArtistNationality = "  south   korea " },
            new() { Title = "Unknown Track", Artist = "Someone", ArtistNationality = "" }
        };

        var groups = SongGrouping.GroupByArtistNationality(songs).ToList();

        Assert.Equal(2, groups.Count);
        Assert.Equal(2, groups.Single(g => g.Key.Equals("South Korea", StringComparison.OrdinalIgnoreCase)).Count());
        Assert.Single(groups.Single(g => g.Key == "Unknown"));
    }
}
