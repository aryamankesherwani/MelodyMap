namespace MelodyMap.Core;

/// <summary>
/// Converts raw song groupings into sorted summaries for display.
/// </summary>
public static class SongOrganizer
{
    public static List<GroupSummary> GroupByLanguage(IEnumerable<Song>? songs)
    {
        return BuildSortedSummaries(SongGrouping.GroupByLanguage(songs), song => song.Language);
    }

    public static List<GroupSummary> GroupByArtistNationality(IEnumerable<Song>? songs)
    {
        return BuildSortedSummaries(SongGrouping.GroupByArtistNationality(songs), song => song.ArtistNationality);
    }

    private static List<GroupSummary> BuildSortedSummaries(
        IEnumerable<IGrouping<string, Song>> groups,
        Func<Song, string?> getField)
    {
        return groups
            .Select(group =>
            {
                var groupSongs = group.ToList();
                return new GroupSummary
                {
                    Name = ChooseDisplayName(group.Key, groupSongs, getField),
                    Count = groupSongs.Count,
                    Songs = groupSongs
                };
            })
            // Keep "Unknown" at the bottom even if it has the most songs, so known groups stay prominent.
            .OrderBy(summary => string.Equals(summary.Name, "Unknown", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
            .ThenByDescending(summary => summary.Count)
            .ThenBy(summary => summary.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string ChooseDisplayName(
        string groupKey,
        List<Song> groupSongs,
        Func<Song, string?> getField)
    {
        if (string.Equals(groupKey, "Unknown", StringComparison.OrdinalIgnoreCase))
        {
            return "Unknown";
        }

        // Pick the most common normalized spelling; break ties with ordinal order so "English" beats "english".
        return groupSongs
            .Select(song => NormalizeSpelling(getField(song)))
            .GroupBy(spelling => spelling, StringComparer.Ordinal)
            .OrderByDescending(spellingGroup => spellingGroup.Count())
            .ThenBy(spellingGroup => spellingGroup.Key, StringComparer.Ordinal)
            .First()
            .Key;
    }

    private static string NormalizeSpelling(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "Unknown";
        }

        return string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
}
