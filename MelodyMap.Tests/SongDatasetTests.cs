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
    public void Lookup_TitleWithSpacedDashAndMultipleArtists_MatchesFirstArtistOnly()
    {
        const string json = """
            [
              {
                "Title": "Sunflower - Spider-Man: Into the Spider-Verse",
                "Artist": "Post Malone, Swae Lee",
                "Language": "English",
                "ArtistNationality": "United States"
              }
            ]
            """;

        var dataset = SongDataset.LoadFromJson(json).Songs;

        var firstArtistMatch = SongDataset.Lookup(new Song { Title = "Sunflower", Artist = "Post Malone" }, dataset);
        var combinedArtistMatch = SongDataset.Lookup(new Song { Title = "Sunflower", Artist = "Post Malone & Swae Lee" }, dataset);
        var secondArtistResult = SongDataset.Lookup(new Song { Title = "Sunflower", Artist = "Swae Lee" }, dataset);

        Assert.Equal("English", firstArtistMatch.Language);
        Assert.Equal("United States", firstArtistMatch.ArtistNationality);
        Assert.Equal("dataset", firstArtistMatch.Source);
        Assert.Equal("high", firstArtistMatch.Confidence);

        Assert.Equal("English", combinedArtistMatch.Language);
        Assert.Equal("United States", combinedArtistMatch.ArtistNationality);
        Assert.Equal("dataset", combinedArtistMatch.Source);
        Assert.Equal("high", combinedArtistMatch.Confidence);

        Assert.Equal("Unknown", secondArtistResult.Language);
        Assert.Equal("Unknown", secondArtistResult.ArtistNationality);
        Assert.Equal("", secondArtistResult.Source);
    }

    [Fact]
    public void Lookup_TitleWithParenthesesAndCoArtist_MatchesFirstArtist()
    {
        const string json = """
            [
              {
                "Title": "What's Up Danger (with Black Caviar)",
                "Artist": "Blackway, Black Caviar",
                "Language": "English",
                "ArtistNationality": "United States"
              }
            ]
            """;

        var dataset = SongDataset.LoadFromJson(json).Songs;
        var output = SongDataset.Lookup(new Song { Title = "What's Up Danger", Artist = "Blackway" }, dataset);

        Assert.Equal("English", output.Language);
        Assert.Equal("United States", output.ArtistNationality);
        Assert.Equal("dataset", output.Source);
        Assert.Equal("high", output.Confidence);
    }

    [Fact]
    public void Lookup_SameTitleDifferentArtist_DoesNotMatch()
    {
        const string json = """
            [
              {
                "Title": "Closer",
                "Artist": "The Chainsmokers, Halsey",
                "Language": "English",
                "ArtistNationality": "United States"
              }
            ]
            """;

        var dataset = SongDataset.LoadFromJson(json).Songs;
        var output = SongDataset.Lookup(new Song { Title = "Closer", Artist = "Nine Inch Nails" }, dataset);

        Assert.Equal("Unknown", output.Language);
        Assert.Equal("Unknown", output.ArtistNationality);
        Assert.Equal("", output.Source);
    }

    [Fact]
    public void Lookup_Stan_MatchesEminemButNotDido()
    {
        const string json = """
            [
              {
                "Title": "Stan",
                "Artist": "Eminem, Dido",
                "Language": "English",
                "ArtistNationality": "United States"
              }
            ]
            """;

        var dataset = SongDataset.LoadFromJson(json).Songs;

        var eminemOutput = SongDataset.Lookup(new Song { Title = "Stan", Artist = "Eminem" }, dataset);
        var didoOutput = SongDataset.Lookup(new Song { Title = "Stan", Artist = "Dido" }, dataset);

        Assert.Equal("English", eminemOutput.Language);
        Assert.Equal("United States", eminemOutput.ArtistNationality);
        Assert.Equal("dataset", eminemOutput.Source);

        Assert.Equal("Unknown", didoOutput.Language);
        Assert.Equal("Unknown", didoOutput.ArtistNationality);
        Assert.Equal("", didoOutput.Source);
    }

    [Fact]
    public void Lookup_BracketOnlyTitle_FallsBackToFullTitleWords()
    {
        const string json = """
            [
              {
                "Title": "(Intro)",
                "Artist": "The Band",
                "Language": "Instrumental",
                "ArtistNationality": "United Kingdom"
              },
              {
                "Title": "[Interlude]",
                "Artist": "The Band",
                "Language": "English",
                "ArtistNationality": "Canada"
              }
            ]
            """;

        var dataset = SongDataset.LoadFromJson(json).Songs;

        var introMatch = SongDataset.Lookup(new Song { Title = "(Intro)", Artist = "The Band" }, dataset);
        var interludeMatch = SongDataset.Lookup(new Song { Title = "Interlude", Artist = "The Band" }, dataset);
        var outroNoMatch = SongDataset.Lookup(new Song { Title = "(Outro)", Artist = "The Band" }, dataset);

        Assert.Equal("Instrumental", introMatch.Language);
        Assert.Equal("United Kingdom", introMatch.ArtistNationality);

        Assert.Equal("English", interludeMatch.Language);
        Assert.Equal("Canada", interludeMatch.ArtistNationality);

        Assert.Equal("Unknown", outroNoMatch.Language);
        Assert.Equal("Unknown", outroNoMatch.ArtistNationality);
    }

    [Fact]
    public void Lookup_DashInsideWordIsNotSeparator_AndSpacedEnAndEmDashesAreSeparators()
    {
        const string json = """
            [
              {
                "Title": "Spider-Man",
                "Artist": "Michael Giacchino",
                "Language": "Instrumental",
                "ArtistNationality": "United States"
              },
              {
                "Title": "Track One \u2013 Live",
                "Artist": "Solo Artist",
                "Language": "English",
                "ArtistNationality": "Canada"
              },
              {
                "Title": "Track Two \u2014 Radio Edit [Bonus]",
                "Artist": "Another Artist",
                "Language": "French",
                "ArtistNationality": "France"
              }
            ]
            """;

        var dataset = SongDataset.LoadFromJson(json).Songs;

        var spiderOnly = SongDataset.Lookup(new Song { Title = "Spider", Artist = "Michael Giacchino" }, dataset);
        var fullSpiderMan = SongDataset.Lookup(new Song { Title = "Spider-Man", Artist = "Michael Giacchino" }, dataset);
        var enDashMatch = SongDataset.Lookup(new Song { Title = "Track One", Artist = "Solo Artist" }, dataset);
        var emDashMatch = SongDataset.Lookup(new Song { Title = "Track Two", Artist = "Another Artist" }, dataset);

        Assert.Equal("Unknown", spiderOnly.Language);
        Assert.Equal("Instrumental", fullSpiderMan.Language);
        Assert.Equal("English", enDashMatch.Language);
        Assert.Equal("French", emDashMatch.Language);
    }

    [Fact]
    public void Lookup_TwoMatchingEntries_FirstInDatasetOrderWins()
    {
        const string json = """
            [
              {
                "Title": "Sunflower - First Entry",
                "Artist": "Post Malone, Swae Lee",
                "Language": "English",
                "ArtistNationality": "United States"
              },
              {
                "Title": "Sunflower (Second Entry)",
                "Artist": "Post Malone",
                "Language": "Spanish",
                "ArtistNationality": "Colombia"
              }
            ]
            """;

        var dataset = SongDataset.LoadFromJson(json).Songs;
        var output = SongDataset.Lookup(new Song { Title = "Sunflower", Artist = "Post Malone" }, dataset);

        Assert.Equal("English", output.Language);
        Assert.Equal("United States", output.ArtistNationality);
        Assert.Equal("dataset", output.Source);
        Assert.Equal("high", output.Confidence);
    }

    [Fact]
    public void Lookup_MatchedEntryWithUserLabels_KeepsUserLabelsAndSourceAndDoesNotMutateInput()
    {
        const string json = """
            [
              {
                "Title": "Sunflower - Spider-Man: Into the Spider-Verse",
                "Artist": "Post Malone, Swae Lee",
                "Language": "English",
                "ArtistNationality": "United States"
              }
            ]
            """;

        var dataset = SongDataset.LoadFromJson(json).Songs;
        var input = new Song
        {
            Title = "Sunflower",
            Artist = "Post Malone",
            Language = "Spanish",
            ArtistNationality = "Unknown",
            Source = "user",
            Confidence = "high"
        };

        var output = SongDataset.Lookup(input, dataset);

        Assert.NotSame(input, output);
        Assert.Equal("Unknown", input.ArtistNationality);
        Assert.Equal("Spanish", output.Language);
        Assert.Equal("United States", output.ArtistNationality);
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

    [Fact]
    public void Lookup_RealDataset_EveryRowResolvesToItsOwnLabels()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "data", "songs.json");
        Assert.True(File.Exists(path), $"Dataset file was not copied to test output: {path}");

        var json = File.ReadAllText(path);
        var loaded = SongDataset.LoadFromJson(json);

        Assert.True(
            loaded.Problems.Count == 0,
            "Real dataset reported problems: " + string.Join("; ", loaded.Problems.Select(p => $"row {p.LineNumber}: {p.Message}")));

        var dataset = loaded.Songs;
        var unreachable = new List<string>();

        for (var i = 0; i < dataset.Count; i++)
        {
            var row = dataset[i];
            var input = new Song
            {
                Title = row.Title,
                Artist = row.Artist
            };

            var output = SongDataset.Lookup(input, dataset);

            if (string.Equals(output.Language, row.Language, StringComparison.Ordinal)
                && string.Equals(output.ArtistNationality, row.ArtistNationality, StringComparison.Ordinal))
            {
                continue;
            }

            var capturingIndex = FindFirstMatchingRowIndex(input, dataset, i);
            var rowLabel = $"row {i + 1} (Title=\"{row.Title}\", Artist=\"{row.Artist}\", expected Language=\"{row.Language}\", ArtistNationality=\"{row.ArtistNationality}\")";

            if (capturingIndex >= 0)
            {
                var capturedBy = dataset[capturingIndex];
                unreachable.Add(
                    $"{rowLabel} was captured by row {capturingIndex + 1} (Title=\"{capturedBy.Title}\", Artist=\"{capturedBy.Artist}\", Language=\"{capturedBy.Language}\", ArtistNationality=\"{capturedBy.ArtistNationality}\")");
            }
            else
            {
                unreachable.Add(
                    $"{rowLabel} returned Language=\"{output.Language}\", ArtistNationality=\"{output.ArtistNationality}\" (no earlier matching row found)");
            }
        }

        Assert.True(
            unreachable.Count == 0,
            $"Found {unreachable.Count} unreachable row(s) in data/songs.json:\n" + string.Join("\n", unreachable));
    }

    [Fact]
    public void Lookup_RealDataset_MultiArtistRowsMatchFirstArtistAndAllArtistsJoined()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "data", "songs.json");
        Assert.True(File.Exists(path), $"Dataset file was not copied to test output: {path}");

        var json = File.ReadAllText(path);
        var loaded = SongDataset.LoadFromJson(json);

        Assert.True(
            loaded.Problems.Count == 0,
            "Real dataset reported problems: " + string.Join("; ", loaded.Problems.Select(p => $"row {p.LineNumber}: {p.Message}")));

        var dataset = loaded.Songs;
        var multiArtistRowsChecked = 0;
        var failures = new List<string>();

        for (var i = 0; i < dataset.Count; i++)
        {
            var row = dataset[i];
            var artists = row.Artist.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (artists.Length < 2)
            {
                continue;
            }

            multiArtistRowsChecked++;

            var queries = new[]
            {
                (Label: "first artist", Artist: artists[0]),
                (Label: "all artists joined with \", \"", Artist: string.Join(", ", artists))
            };

            foreach (var query in queries)
            {
                var input = new Song
                {
                    Title = row.Title,
                    Artist = query.Artist
                };

                var output = SongDataset.Lookup(input, dataset);
                var hasExpectedLabels = string.Equals(output.Language, row.Language, StringComparison.Ordinal)
                    && string.Equals(output.ArtistNationality, row.ArtistNationality, StringComparison.Ordinal);
                var hasKnownLabel = !TextRules.IsMissingLabel(row.Language) || !TextRules.IsMissingLabel(row.ArtistNationality);
                var matched = hasExpectedLabels && (!hasKnownLabel || string.Equals(output.Source, "dataset", StringComparison.Ordinal));

                if (!matched)
                {
                    var capturingIndex = FindFirstMatchingRowIndex(input, dataset, i);
                    var detail = capturingIndex >= 0
                        ? $"captured by row {capturingIndex + 1} (Title=\"{dataset[capturingIndex].Title}\", Artist=\"{dataset[capturingIndex].Artist}\")"
                        : $"returned Language=\"{output.Language}\", ArtistNationality=\"{output.ArtistNationality}\", Source=\"{output.Source}\"";

                    failures.Add(
                        $"row {i + 1} (Title=\"{row.Title}\", Artist=\"{row.Artist}\") failed lookup using {query.Label} (\"{query.Artist}\"): {detail}");
                }
            }
        }

        Assert.True(multiArtistRowsChecked > 0, "Expected at least one multi-artist row in data/songs.json.");
        Assert.True(
            failures.Count == 0,
            $"Found {failures.Count} multi-artist lookup failure(s) in data/songs.json:\n" + string.Join("\n", failures));
    }

    private static int FindFirstMatchingRowIndex(Song input, List<Song> dataset, int exclusiveEndIndex)
    {
        for (var j = 0; j < exclusiveEndIndex; j++)
        {
            var candidate = dataset[j];
            // Probe with sentinel labels so even rows with Unknown fields register as a match.
            var probe = new Song
            {
                Title = candidate.Title,
                Artist = candidate.Artist,
                Language = "__PROBE__",
                ArtistNationality = "__PROBE__"
            };

            var result = SongDataset.Lookup(input, [probe]);
            if (string.Equals(result.Source, "dataset", StringComparison.Ordinal))
            {
                return j;
            }
        }

        return -1;
    }
}
