namespace MelodyMap.Core;

/// <summary>
/// Holds the songs parsed from input along with any problems found.
/// </summary>
public class SongParseResult
{
    public List<Song> Songs { get; set; } = [];
    public List<SongParseProblem> Problems { get; set; } = [];
}
