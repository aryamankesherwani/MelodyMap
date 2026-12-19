namespace MelodyMap.Core;

/// <summary>
/// Holds verified iTunes preview details for a matched song.
/// </summary>
public class PreviewInfo
{
    public string TrackName { get; set; } = "";
    public string ArtistName { get; set; } = "";
    public string PreviewUrl { get; set; } = "";
    public string? ArtworkUrl { get; set; }
    public string? TrackViewUrl { get; set; }
}
