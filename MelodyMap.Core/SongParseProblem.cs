namespace MelodyMap.Core;

/// <summary>
/// Describes a single problem found while parsing pasted songs or a CSV file.
/// </summary>
public class SongParseProblem
{
    // 1-based line or row number so the user can find the issue in their input.
    public int LineNumber { get; set; }

    public string Message { get; set; } = "";
}
