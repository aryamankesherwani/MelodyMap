using MelodyMap.Core;
using Microsoft.Extensions.Logging;

namespace MelodyMap.Web.Services;

/// <summary>
/// Holds the song dataset loaded once at app startup, plus any load error or warning.
/// </summary>
public class DatasetStore
{
    public IReadOnlyList<Song> Songs { get; }
    public string? LoadMessage { get; }
    public IReadOnlyList<SongParseProblem> Problems { get; }

    public DatasetStore(IReadOnlyList<Song> songs, string? loadMessage = null, IReadOnlyList<SongParseProblem>? problems = null)
    {
        Songs = songs;
        LoadMessage = loadMessage;
        Problems = problems ?? [];
    }

    public static DatasetStore LoadFromAppDirectory(string baseDirectory, ILogger? logger = null)
    {
        var datasetPath = Path.Combine(baseDirectory, "data", "songs.json");

        if (!File.Exists(datasetPath))
        {
            logger?.LogWarning("The song dataset file (data/songs.json) was not found. Starting with an empty dataset.");
            return new DatasetStore(
                [],
                "The song dataset file (data/songs.json) was not found. You can still use MelodyMap, but songs without your own labels will appear as Unknown.");
        }

        string jsonText;
        try
        {
            jsonText = File.ReadAllText(datasetPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger?.LogWarning("The song dataset file (data/songs.json) could not be read. Starting with an empty dataset.");
            return new DatasetStore(
                [],
                $"The song dataset file (data/songs.json) could not be read: {ex.Message} Songs without your own labels will appear as Unknown.");
        }

        var parseResult = SongDataset.LoadFromJson(jsonText);

        if (parseResult.Songs.Count == 0 && parseResult.Problems.Count > 0)
        {
            var firstProblem = parseResult.Problems[0].Message;
            logger?.LogWarning(
                "The song dataset (data/songs.json) is invalid: {ProblemCount} problem(s) found. Starting with an empty dataset.",
                parseResult.Problems.Count);
            return new DatasetStore(
                [],
                $"The song dataset (data/songs.json) is invalid: {firstProblem} Songs without your own labels will appear as Unknown.",
                parseResult.Problems);
        }

        if (parseResult.Problems.Count > 0)
        {
            logger?.LogWarning(
                "The song dataset (data/songs.json) loaded {SongCount} song(s) with {ProblemCount} problem(s).",
                parseResult.Songs.Count,
                parseResult.Problems.Count);
            return new DatasetStore(
                parseResult.Songs,
                $"The song dataset loaded {parseResult.Songs.Count} songs, but {parseResult.Problems.Count} problem(s) were found in data/songs.json.",
                parseResult.Problems);
        }

        return new DatasetStore(parseResult.Songs);
    }
}
