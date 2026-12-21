namespace MelodyMap.Core;

/// <summary>
/// Runs playlist input through parsing, dataset lookup, and summary grouping.
/// </summary>
public static class PlaylistProcessor
{
    public static PlaylistResult FromPastedText(string? text, IEnumerable<Song>? dataset)
    {
        return BuildResult(SongParser.ParsePastedList(text), dataset);
    }

    public static PlaylistResult FromCsvText(string? csvText, IEnumerable<Song>? dataset)
    {
        return BuildResult(CsvSongReader.Read(csvText), dataset);
    }

    public static List<Song> GetSongsByArtist(IEnumerable<Song>? songs, string? artistName)
    {
        if (songs is null || string.IsNullOrWhiteSpace(artistName))
        {
            return [];
        }

        var targetArtist = TextRules.NormalizeSpaces(artistName);

        return songs
            .Where(song => song is not null
                && string.Equals(TextRules.NormalizeSpaces(song.Artist), targetArtist, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private static PlaylistResult BuildResult(SongParseResult parseResult, IEnumerable<Song>? dataset)
    {
        // Materialize once so a lazy dataset sequence is not re-enumerated for every song.
        var datasetList = dataset?.ToList();

        var songs = parseResult.Songs
            .Select(song => SongDataset.Lookup(song, datasetList))
            .ToList();

        return new PlaylistResult
        {
            Songs = songs,
            LanguageSummaries = SongOrganizer.SummarizeByLanguage(songs),
            ArtistNationalitySummaries = SongOrganizer.SummarizeByArtistNationality(songs),
            Problems = parseResult.Problems,
            // Count only songs where both classification fields are still missing.
            UnknownCount = songs.Count(IsFullyUnknown)
        };
    }

    private static bool IsFullyUnknown(Song song)
    {
        return TextRules.IsMissingLabel(song.Language) && TextRules.IsMissingLabel(song.ArtistNationality);
    }
}
