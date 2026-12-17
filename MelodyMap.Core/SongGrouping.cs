namespace MelodyMap.Core;

/// <summary>
/// Basic grouping helpers moved from the original console prototype.
/// </summary>
public static class SongGrouping
{
    public static IEnumerable<IGrouping<string, Song>> GroupByLanguage(IEnumerable<Song>? songs)
    {
        return GroupByField(songs, song => song.Language);
    }

    public static IEnumerable<IGrouping<string, Song>> GroupByArtistNationality(IEnumerable<Song>? songs)
    {
        return GroupByField(songs, song => song.ArtistNationality);
    }

    private static IEnumerable<IGrouping<string, Song>> GroupByField(
        IEnumerable<Song>? songs,
        Func<Song, string?> getField)
    {
        if (songs is null)
        {
            return [];
        }

        // Normalize keys so differences in capitalization or extra spaces do not split groups.
        return songs
            .Where(song => song is not null)
            .GroupBy(
                song => NormalizeGroupKey(getField(song)),
                StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string NormalizeGroupKey(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "Unknown";
        }

        // Collapse leading, trailing, and repeated spaces into single spaces.
        return string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
