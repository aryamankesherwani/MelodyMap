namespace MelodyMap.Core;

/// <summary>
/// Holds the processed playlist songs, grouped summaries, parse problems, and unknown count.
/// </summary>
public class PlaylistResult
{
    public List<Song> Songs { get; set; } = [];
    public List<GroupSummary> LanguageSummaries { get; set; } = [];
    public List<GroupSummary> ArtistNationalitySummaries { get; set; } = [];
    public List<SongParseProblem> Problems { get; set; } = [];
    public int UnknownCount { get; set; }
}
