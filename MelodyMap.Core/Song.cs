namespace MelodyMap.Core;

/// <summary>
/// Represents a single song and where its classification came from.
/// </summary>
public class Song
{
    public string Title { get; set; } = "";
    public string Artist { get; set; } = "";

    // Language and ArtistNationality are kept separate so we never assume one from the other.
    public string Language { get; set; } = "Unknown";

    // Where the artist is from (origin), not necessarily where they currently live.
    public string ArtistNationality { get; set; } = "Unknown";

    // Tracks where the classification came from: "dataset", "rule", or "user".
    public string Source { get; set; } = "";

    // Tracks how sure we are: "high", "medium", "low", or "unknown".
    public string Confidence { get; set; } = "unknown";
}
