using MelodyMap.Core;

namespace MelodyMap.Tests;

public class TextRulesTests
{
    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData("\t\r\n  ", "")]
    [InlineData("Hindi", "Hindi")]
    [InlineData("  Hindi  ", "Hindi")]
    [InlineData("  South   Korea  ", "South Korea")]
    [InlineData("Arijit\t\tSingh\r\nLive", "Arijit Singh Live")]
    [InlineData("तेरे   नाम", "तेरे नाम")]
    public void NormalizeSpaces_NormalizesWhitespaceAndNull(string? input, string expected)
    {
        Assert.Equal(expected, TextRules.NormalizeSpaces(input));
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("   ", true)]
    [InlineData("\t\r\n", true)]
    [InlineData("Unknown", true)]
    [InlineData("unknown", true)]
    [InlineData("UNKNOWN", true)]
    [InlineData("  uNkNoWn \t ", true)]
    [InlineData("Hindi", false)]
    [InlineData("  English  ", false)]
    [InlineData("Unknown artist", false)]
    [InlineData("Not Unknown", false)]
    public void IsMissingLabel_IdentifiesBlankAndUnknownLabels(string? input, bool expected)
    {
        Assert.Equal(expected, TextRules.IsMissingLabel(input));
    }

    [Fact]
    public void SplitWords_LowercasesAndPreservesUnicodeCombiningMarks()
    {
        Assert.Empty(TextRules.SplitWords(null));
        Assert.Empty(TextRules.SplitWords("   "));
        Assert.Empty(TextRules.SplitWords("& - !"));
        Assert.Equal(["post", "malone", "swae", "lee"], TextRules.SplitWords("Post Malone & Swae-Lee!"));
        Assert.Equal(["तेरे", "नाम"], TextRules.SplitWords("तेरे नाम"));
        Assert.Equal(["밤편지"], TextRules.SplitWords("밤편지"));
    }

    [Fact]
    public void ContainsWordSequence_MatchesOnlyConsecutiveWholeWords()
    {
        string[] haystack = ["post", "malone", "swae", "lee"];

        Assert.True(TextRules.ContainsWordSequence(haystack, ["post", "malone"]));
        Assert.True(TextRules.ContainsWordSequence(haystack, ["swae", "lee"]));
        Assert.False(TextRules.ContainsWordSequence(haystack, ["post", "lee"]));
        Assert.False(TextRules.ContainsWordSequence(haystack, ["mal"]));
        Assert.False(TextRules.ContainsWordSequence(haystack, []));
        Assert.False(TextRules.ContainsWordSequence(["post"], ["post", "malone"]));
    }
}
