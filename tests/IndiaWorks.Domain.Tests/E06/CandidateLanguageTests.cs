using IndiaWorks.Domain.E06;
using Xunit;

namespace IndiaWorks.Domain.Tests.E06;

public sealed class CandidateLanguageTests
{
    [Fact]
    public void Create_WithLanguageCodeOnly_LeavesSkillLevelsUnset()
    {
        var profileId = Guid.NewGuid();

        var language = CandidateLanguage.Create(profileId, "hindi");

        Assert.NotEqual(Guid.Empty, language.Id);
        Assert.Equal(profileId, language.CandidateProfileId);
        Assert.Equal("HINDI", language.LanguageCode);
        Assert.Null(language.SpeakingLevel);
        Assert.Null(language.ReadingLevel);
        Assert.Null(language.WritingLevel);
        Assert.True(language.CreatedAt <= DateTime.UtcNow);
        Assert.Null(language.UpdatedAt);
    }

    [Fact]
    public void Create_WithIndependentSpeakingReadingWritingLevels_StoresEachLevel()
    {
        var language = CandidateLanguage.Create(
            Guid.NewGuid(),
            " english ",
            speakingLevel: " fluent ",
            readingLevel: "professional",
            writingLevel: " limited ");

        Assert.Equal("ENGLISH", language.LanguageCode);
        Assert.Equal("FLUENT", language.SpeakingLevel);
        Assert.Equal("PROFESSIONAL", language.ReadingLevel);
        Assert.Equal("LIMITED", language.WritingLevel);
    }

    [Fact]
    public void MultipleLanguages_ForSameProfile_KeepIndependentLevels()
    {
        var profileId = Guid.NewGuid();

        var languages = new List<CandidateLanguage>
        {
            CandidateLanguage.Create(profileId, "HINDI", "NATIVE", "NATIVE", "NATIVE"),
            CandidateLanguage.Create(profileId, "ENGLISH", "FLUENT", "FLUENT", "INTERMEDIATE"),
            CandidateLanguage.Create(profileId, "MARATHI", "INTERMEDIATE", null, null)
        };

        Assert.Equal(3, languages.Count);
        Assert.Equal(3, languages.Select(l => l.Id).Distinct().Count());
        Assert.All(languages, l => Assert.Equal(profileId, l.CandidateProfileId));
        Assert.Equal(new[] { "HINDI", "ENGLISH", "MARATHI" }, languages.Select(l => l.LanguageCode).ToArray());
        Assert.Equal("FLUENT", languages[1].SpeakingLevel);
        Assert.Equal("INTERMEDIATE", languages[1].WritingLevel);
        Assert.Null(languages[2].ReadingLevel);
    }

    [Fact]
    public void SetSpeakingLevel_UpdatesOnlySpeakingLevel()
    {
        var language = CandidateLanguage.Create(Guid.NewGuid(), "ENGLISH", "LIMITED", "FLUENT", "FLUENT");

        language.SetSpeakingLevel("FLUENT");

        Assert.Equal("FLUENT", language.SpeakingLevel);
        Assert.Equal("FLUENT", language.ReadingLevel);
        Assert.Equal("FLUENT", language.WritingLevel);
        Assert.NotNull(language.UpdatedAt);
    }

    [Fact]
    public void SetReadingLevel_WithNull_ClearsReadingLevel()
    {
        var language = CandidateLanguage.Create(Guid.NewGuid(), "ENGLISH", "FLUENT", "FLUENT", "FLUENT");

        language.SetReadingLevel(null);

        Assert.Null(language.ReadingLevel);
        Assert.Equal("FLUENT", language.SpeakingLevel);
    }

    [Fact]
    public void SetWritingLevel_UpdatesWritingLevel()
    {
        var language = CandidateLanguage.Create(Guid.NewGuid(), "ENGLISH");

        language.SetWritingLevel("INTERMEDIATE");

        Assert.Equal("INTERMEDIATE", language.WritingLevel);
    }

    [Fact]
    public void UpdateLevels_ReplacesAllThreeLevels()
    {
        var language = CandidateLanguage.Create(Guid.NewGuid(), "ENGLISH", "NATIVE", "NATIVE", "NATIVE");

        language.UpdateLevels("intermediate", "fluent", null);

        Assert.Equal("INTERMEDIATE", language.SpeakingLevel);
        Assert.Equal("FLUENT", language.ReadingLevel);
        Assert.Null(language.WritingLevel);
        Assert.NotNull(language.UpdatedAt);
    }

    [Fact]
    public void UpdateLevels_WithOverlongValue_ThrowsAndKeepsPreviousLevels()
    {
        var language = CandidateLanguage.Create(Guid.NewGuid(), "ENGLISH", "NATIVE", "NATIVE", "NATIVE");

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            language.UpdateLevels("FLUENT", new string('A', 21), null));

        Assert.Equal("readingLevel", ex.ParamName);
        Assert.Equal("NATIVE", language.SpeakingLevel);
        Assert.Equal("NATIVE", language.ReadingLevel);
        Assert.Equal("NATIVE", language.WritingLevel);
    }

    [Fact]
    public void Create_WithEmptyCandidateProfileId_ThrowsArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            CandidateLanguage.Create(Guid.Empty, "HINDI"));

        Assert.Equal("candidateProfileId", ex.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithMissingLanguageCode_ThrowsArgumentException(string languageCode)
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            CandidateLanguage.Create(Guid.NewGuid(), languageCode));

        Assert.Equal("languageCode", ex.ParamName);
    }

    [Fact]
    public void Create_WithOverlongLanguageCode_ThrowsArgumentOutOfRangeException()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateLanguage.Create(Guid.NewGuid(), new string('A', 11)));

        Assert.Equal("languageCode", ex.ParamName);
    }

    [Fact]
    public void Create_WithOverlongSpeakingLevel_ThrowsArgumentOutOfRangeException()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateLanguage.Create(Guid.NewGuid(), "HINDI", speakingLevel: new string('A', 21)));

        Assert.Equal("speakingLevel", ex.ParamName);
    }

    [Fact]
    public void SetWritingLevel_WithOverlongValue_ThrowsAndKeepsPreviousValue()
    {
        var language = CandidateLanguage.Create(Guid.NewGuid(), "HINDI", writingLevel: "FLUENT");

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => language.SetWritingLevel(new string('A', 21)));

        Assert.Equal("writingLevel", ex.ParamName);
        Assert.Equal("FLUENT", language.WritingLevel);
    }
}
