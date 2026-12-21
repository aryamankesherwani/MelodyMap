using System.Text.Json;
using MelodyMap.Core;

namespace MelodyMap.Tests;

public class SongDatasetTests
{
    private const string SampleJson = """
        [
          {
            "Title": "Tere Naam",
            "Artist": "Udit Narayan",
            "Language": "Hindi",
            "ArtistNationality": "India"
          },
          {
            "Title": "Dynamite",
            "Artist": "BTS",
            "Language": "English",
            "ArtistNationality": "South Korea"
          }
        ]
        """;

    [Fact]
    public void LoadFromJson_ValidJson_LoadsSongsWithNoProblems()
    {
        var result = SongDataset.LoadFromJson(SampleJson);

        Assert.Empty(result.Problems);
        Assert.Equal(2, result.Songs.Count);
        Assert.Equal("Tere Naam", result.Songs[0].Title);
        Assert.Equal("Udit Narayan", result.Songs[0].Artist);
        Assert.Equal("Hindi", result.Songs[0].Language);
        Assert.Equal("India", result.Songs[0].ArtistNationality);
        Assert.Equal("dataset", result.Songs[0].Source);
        Assert.Equal("high", result.Songs[0].Confidence);
    }

    [Fact]
    public void LoadFromJson_EmptyOrInvalidJson_ReturnsNoSongsAndReportsProblem()
    {
        var nullResult = SongDataset.LoadFromJson(null);
        var emptyResult = SongDataset.LoadFromJson("   ");
        var badSyntaxResult = SongDataset.LoadFromJson("[{ \"Title\": \"Broken\" ");
        var objectRootResult = SongDataset.LoadFromJson("{ \"Title\": \"Not an array\" }");

        Assert.Empty(nullResult.Songs);
        Assert.Single(nullResult.Problems);

        Assert.Empty(emptyResult.Songs);
        Assert.Single(emptyResult.Problems);

        Assert.Empty(badSyntaxResult.Songs);
        Assert.Single(badSyntaxResult.Problems);

        Assert.Empty(objectRootResult.Songs);
        Assert.Single(objectRootResult.Problems);
    }

    [Fact]
    public void LoadFromJson_MissingTitleOrArtistAndNonObjectEntry_ReportsProblemsAndSkipsBadEntries()
    {
        var json = """
            [
              { "Title": "", "Artist": "BTS", "Language": "English", "ArtistNationality": "South Korea" },
              { "Title": "Dynamite", "Language": "English", "ArtistNationality": "South Korea" },
              "not an object",
              { "Title": "Tere Naam", "Artist": "Udit Narayan", "Language": "Hindi", "ArtistNationality": "India" }
            ]
            """;

        var result = SongDataset.LoadFromJson(json);

        var song = Assert.Single(result.Songs);
        Assert.Equal("Tere Naam", song.Title);

        Assert.Equal(3, result.Problems.Count);
        Assert.Equal(1, result.Problems[0].LineNumber);
        Assert.Contains("Title", result.Problems[0].Message);

        Assert.Equal(2, result.Problems[1].LineNumber);
        Assert.Contains("Artist", result.Problems[1].Message);

        Assert.Equal(3, result.Problems[2].LineNumber);
        Assert.Contains("object", result.Problems[2].Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void LoadFromJson_DuplicateEntries_KeepsFirstAndReportsDuplicate()
    {
        var json = """
            [
              { "Title": "Tere Naam", "Artist": "Udit Narayan", "Language": "Hindi", "ArtistNationality": "India" },
              { "Title": "  tere   naam ", "Artist": "UDIT NARAYAN", "Language": "English", "ArtistNationality": "USA" }
            ]
            """;

        var result = SongDataset.LoadFromJson(json);

        var song = Assert.Single(result.Songs);
        Assert.Equal("Hindi", song.Language);
        Assert.Equal("India", song.ArtistNationality);

        var problem = Assert.Single(result.Problems);
        Assert.Equal(2, problem.LineNumber);
        Assert.Contains("Duplicate", problem.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Lookup_FoundSong_ReturnsNewSongWithDatasetLabelsWithoutMutatingInput()
    {
        var dataset = SongDataset.LoadFromJson(SampleJson).Songs;
        var input = new Song
        {
            Title = "Tere Naam",
            Artist = "Udit Narayan"
        };

        var output = SongDataset.Lookup(input, dataset);

        Assert.NotSame(input, output);
        Assert.Equal("Unknown", input.Language);
        Assert.Equal("Unknown", input.ArtistNationality);
        Assert.Equal("", input.Source);
        Assert.Equal("unknown", input.Confidence);

        Assert.Equal("Hindi", output.Language);
        Assert.Equal("India", output.ArtistNationality);
        Assert.Equal("dataset", output.Source);
        Assert.Equal("high", output.Confidence);
    }

    [Fact]
    public void Lookup_NotFoundSong_ReturnsUnchangedCopy()
    {
        var dataset = SongDataset.LoadFromJson(SampleJson).Songs;
        var input = new Song
        {
            Title = "Nonexistent Song",
            Artist = "Unknown Artist",
            Language = "Unknown",
            ArtistNationality = "Unknown",
            Source = "rule",
            Confidence = "low"
        };

        var output = SongDataset.Lookup(input, dataset);

        Assert.NotSame(input, output);
        Assert.Equal("Nonexistent Song", output.Title);
        Assert.Equal("Unknown Artist", output.Artist);
        Assert.Equal("Unknown", output.Language);
        Assert.Equal("Unknown", output.ArtistNationality);
        Assert.Equal("rule", output.Source);
        Assert.Equal("low", output.Confidence);
    }

    [Fact]
    public void Lookup_IgnoresCaseAndExtraSpacesWhenMatching()
    {
        var dataset = SongDataset.LoadFromJson(SampleJson).Songs;
        var input = new Song
        {
            Title = "   dynamite   ",
            Artist = "  bTs "
        };

        var output = SongDataset.Lookup(input, dataset);

        Assert.Equal("English", output.Language);
        Assert.Equal("South Korea", output.ArtistNationality);
        Assert.Equal("dataset", output.Source);
        Assert.Equal("high", output.Confidence);
    }

    [Fact]
    public void Lookup_ExistingLabels_AreNotOverwritten()
    {
        var dataset = SongDataset.LoadFromJson(SampleJson).Songs;
        var input = new Song
        {
            Title = "Dynamite",
            Artist = "BTS",
            Language = "Korean",
            ArtistNationality = "Korea",
            Source = "rule",
            Confidence = "medium"
        };

        var output = SongDataset.Lookup(input, dataset);

        Assert.NotSame(input, output);
        Assert.Equal("Korean", output.Language);
        Assert.Equal("Korea", output.ArtistNationality);
        Assert.Equal("rule", output.Source);
        Assert.Equal("medium", output.Confidence);
    }

    [Fact]
    public void Lookup_UnknownTreatedAsMissing_FillsOnlyUnknownFields()
    {
        var dataset = SongDataset.LoadFromJson(SampleJson).Songs;
        var input = new Song
        {
            Title = "Tere Naam",
            Artist = "Udit Narayan",
            Language = "  unknown  ",
            ArtistNationality = "India",
            Source = "rule",
            Confidence = "low"
        };

        var output = SongDataset.Lookup(input, dataset);

        Assert.Equal("Hindi", output.Language);
        Assert.Equal("India", output.ArtistNationality);
        Assert.Equal("dataset", output.Source);
        Assert.Equal("high", output.Confidence);
    }

    [Fact]
    public void Lookup_UserLabelledSong_FillsMissingFieldAndKeepsSourceUserAndConfidence()
    {
        var dataset = SongDataset.LoadFromJson(SampleJson).Songs;
        var input = new Song
        {
            Title = "Tere Naam",
            Artist = "Udit Narayan",
            Language = "Hindi",
            ArtistNationality = "Unknown",
            Source = "user",
            Confidence = "high"
        };

        var output = SongDataset.Lookup(input, dataset);

        Assert.NotSame(input, output);
        Assert.Equal("Hindi", output.Language);
        Assert.Equal("India", output.ArtistNationality);
        Assert.Equal("user", output.Source);
        Assert.Equal("high", output.Confidence);
    }

    [Fact]
    public void LoadFromJson_RealDatasetFile_IsValidAndMatchesAllowedValues()
    {
        var allowedLanguages = new HashSet<string>(StringComparer.Ordinal)
        {
            "English",
            "Hindi",
            "Punjabi",
            "Spanish",
            "Portuguese",
            "French",
            "Russian",
            "Japanese",
            "Korean",
            "Haryanvi",
            "Instrumental",
            "Unknown"
        };

        var allowedNationalities = new HashSet<string>(StringComparer.Ordinal)
        {
            "United States",
            "United Kingdom",
            "India",
            "Australia",
            "Canada",
            "Japan",
            "Russia",
            "France",
            "Brazil",
            "Germany",
            "Italy",
            "Bulgaria",
            "South Korea",
            "Colombia",
            "Israel",
            "Norway",
            "Iceland",
            "Puerto Rico",
            "Unknown"
        };

        var path = Path.Combine(AppContext.BaseDirectory, "data", "songs.json");
        Assert.True(File.Exists(path), $"Dataset file was not copied to test output: {path}");

        var json = File.ReadAllText(path);
        var result = SongDataset.LoadFromJson(json);

        Assert.True(
            result.Problems.Count == 0,
            "Real dataset reported problems: " + string.Join("; ", result.Problems.Select(p => $"row {p.LineNumber}: {p.Message}")));

        using var document = JsonDocument.Parse(json);
        var rawSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rawRowNumber = 0;

        foreach (var element in document.RootElement.EnumerateArray())
        {
            rawRowNumber++;
            var rawTitle = element.TryGetProperty("Title", out var titleProp) && titleProp.ValueKind == JsonValueKind.String
                ? titleProp.GetString()
                : null;
            var rawArtist = element.TryGetProperty("Artist", out var artistProp) && artistProp.ValueKind == JsonValueKind.String
                ? artistProp.GetString()
                : null;

            var rowLabel = $"row {rawRowNumber} (Title=\"{rawTitle}\", Artist=\"{rawArtist}\")";

            Assert.True(!string.IsNullOrWhiteSpace(rawTitle), $"Empty Title at {rowLabel}.");
            Assert.True(rawTitle == rawTitle.Trim(), $"Title has leading or trailing spaces at {rowLabel}.");
            Assert.True(!string.IsNullOrWhiteSpace(rawArtist), $"Empty Artist at {rowLabel}.");
            Assert.True(rawArtist == rawArtist.Trim(), $"Artist has leading or trailing spaces at {rowLabel}.");

            var key = $"{TextRules.NormalizeSpaces(rawTitle)}\0{TextRules.NormalizeSpaces(rawArtist)}";
            Assert.True(rawSeen.Add(key), $"Duplicate Title + Artist at {rowLabel}.");
        }

        Assert.Equal(rawRowNumber, result.Songs.Count);

        var loadedSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < result.Songs.Count; i++)
        {
            var song = result.Songs[i];
            var rowLabel = $"row {i + 1} (Title=\"{song.Title}\", Artist=\"{song.Artist}\")";

            Assert.True(!string.IsNullOrWhiteSpace(song.Title), $"Empty Title at {rowLabel}.");
            Assert.True(song.Title == song.Title.Trim(), $"Title has leading or trailing spaces at {rowLabel}.");
            Assert.True(!string.IsNullOrWhiteSpace(song.Artist), $"Empty Artist at {rowLabel}.");
            Assert.True(song.Artist == song.Artist.Trim(), $"Artist has leading or trailing spaces at {rowLabel}.");

            var key = $"{TextRules.NormalizeSpaces(song.Title)}\0{TextRules.NormalizeSpaces(song.Artist)}";
            Assert.True(loadedSeen.Add(key), $"Duplicate Title + Artist at {rowLabel}.");

            Assert.True(
                allowedLanguages.Contains(song.Language),
                $"Invalid Language \"{song.Language}\" at {rowLabel}.");
            Assert.True(
                allowedNationalities.Contains(song.ArtistNationality),
                $"Invalid ArtistNationality \"{song.ArtistNationality}\" at {rowLabel}.");
        }
    }
}
