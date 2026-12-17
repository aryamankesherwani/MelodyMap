namespace MelodyMap.Core;

/// <summary>
/// Converts raw song groupings into sorted summaries for display.
/// </summary>
public static class SongOrganizer
{
    public static List<GroupSummary> GroupByLanguage(IEnumerable<Song>? songs)
    {
        return BuildSortedSummaries(SongGrouping.GroupByLanguage(songs));
    }

    public static List<GroupSummary> GroupByArtistNationality(IEnumerable<Song>? songs)
    {
        return BuildSortedSummaries(SongGrouping.GroupByArtistNationality(songs));
    }

    private static List<GroupSummary> BuildSortedSummaries(IEnumerable<IGrouping<string, Song>> groups)
    {
        return groups
            .Select(group =>
            {
                var groupSongs = group.ToList();
                return new GroupSummary
                {
                    Name = group.Key,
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
}
