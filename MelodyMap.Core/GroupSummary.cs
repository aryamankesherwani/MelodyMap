namespace MelodyMap.Core;

/// <summary>
/// Holds the name, song count, and songs for one group (for example, a language or nationality).
/// </summary>
public class GroupSummary
{
    public string Name { get; set; } = "";
    public int Count => Songs.Count;
    public List<Song> Songs { get; set; } = [];
}
