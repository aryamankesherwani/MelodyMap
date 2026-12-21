using MelodyMap.Web.Services;
using Microsoft.Extensions.Logging;

namespace MelodyMap.Tests;

public class DatasetStoreTests
{
    [Fact]
    public void LoadFromAppDirectory_MissingFile_LogsSingleWarningAndReturnsEmptyDataset()
    {
        var tempDir = CreateTempDirectory();
        try
        {
            var logger = new RecordingLogger();

            var store = DatasetStore.LoadFromAppDirectory(tempDir, logger);

            Assert.Empty(store.Songs);
            Assert.NotNull(store.LoadMessage);
            var warning = Assert.Single(logger.Entries);
            Assert.Equal(LogLevel.Warning, warning.Level);
            Assert.Contains("not found", warning.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void LoadFromAppDirectory_InvalidJson_LogsSingleWarningWithProblemCountAndNoFileContents()
    {
        var tempDir = CreateTempDirectory();
        try
        {
            const string secretSnippet = "SENSITIVE_SECRET_TOKEN_12345";
            WriteDataset(tempDir, $"{{ \"broken\": \"{secretSnippet}\"");
            var logger = new RecordingLogger();

            var store = DatasetStore.LoadFromAppDirectory(tempDir, logger);

            Assert.Empty(store.Songs);
            Assert.Single(store.Problems);
            var warning = Assert.Single(logger.Entries);
            Assert.Equal(LogLevel.Warning, warning.Level);
            Assert.Contains("1", warning.Message);
            Assert.DoesNotContain(secretSnippet, warning.Message);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void LoadFromAppDirectory_DatasetWithProblems_LogsSingleWarningWithProblemCountAndNoFileContents()
    {
        var tempDir = CreateTempDirectory();
        try
        {
            const string secretTitle = "PRIVATE_SECRET_SONG_TITLE_98765";
            var json = $$"""
                [
                  { "Title": "Valid Song", "Artist": "Artist A", "Language": "English", "ArtistNationality": "UK" },
                  { "Title": "{{secretTitle}}", "Artist": "Artist B" },
                  { "Title": "{{secretTitle}}", "Artist": "Artist B" },
                  { "Title": "Missing Artist" }
                ]
                """;
            WriteDataset(tempDir, json);
            var logger = new RecordingLogger();

            var store = DatasetStore.LoadFromAppDirectory(tempDir, logger);

            Assert.Equal(2, store.Songs.Count);
            Assert.Equal(2, store.Problems.Count);
            var warning = Assert.Single(logger.Entries);
            Assert.Equal(LogLevel.Warning, warning.Level);
            Assert.Contains("2 problem(s)", warning.Message);
            Assert.DoesNotContain(secretTitle, warning.Message);
            Assert.DoesNotContain("Valid Song", warning.Message);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void LoadFromAppDirectory_ValidDataset_LogsNoWarnings()
    {
        var tempDir = CreateTempDirectory();
        try
        {
            var json = """
                [
                  { "Title": "Valid Song", "Artist": "Artist A", "Language": "English", "ArtistNationality": "UK" }
                ]
                """;
            WriteDataset(tempDir, json);
            var logger = new RecordingLogger();

            var store = DatasetStore.LoadFromAppDirectory(tempDir, logger);

            Assert.Single(store.Songs);
            Assert.Empty(store.Problems);
            Assert.Null(store.LoadMessage);
            Assert.Empty(logger.Entries);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"melodymap-dataset-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }

    private static void WriteDataset(string baseDir, string content)
    {
        var dataDir = Path.Combine(baseDir, "data");
        Directory.CreateDirectory(dataDir);
        File.WriteAllText(Path.Combine(dataDir, "songs.json"), content);
    }

    private sealed class RecordingLogger : ILogger
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add((logLevel, formatter(state, exception)));
        }
    }
}
