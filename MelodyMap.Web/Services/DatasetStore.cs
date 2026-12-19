using MelodyMap.Core;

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

    public static DatasetStore LoadFromAppDirectory(string baseDirectory)
    {
        var datasetPath = Path.Combine(baseDirectory, "data", "songs.json");

        if (!File.Exists(datasetPath))
        {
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
            return new DatasetStore(
                [],
                $"The song dataset file (data/songs.json) could not be read: {ex.Message} Songs without your own labels will appear as Unknown.");
        }

        var parseResult = SongDataset.LoadFromJson(jsonText);

        if (parseResult.Songs.Count == 0 && parseResult.Problems.Count > 0)
        {
            var firstProblem = parseResult.Problems[0].Message;
            return new DatasetStore(
                [],
                $"The song dataset (data/songs.json) is invalid: {firstProblem} Songs without your own labels will appear as Unknown.",
                parseResult.Problems);
        }

        if (parseResult.Problems.Count > 0)
        {
            return new DatasetStore(
                parseResult.Songs,
                $"The song dataset loaded {parseResult.Songs.Count} songs, but {parseResult.Problems.Count} problem(s) were found in data/songs.json.",
                parseResult.Problems);
        }

        return new DatasetStore(parseResult.Songs);
    }
}
