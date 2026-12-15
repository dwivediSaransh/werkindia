using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E06;
using Xunit;

namespace IndiaWorks.Domain.Tests.E06;

public sealed class CandidateSkillTests
{
    [Fact]
    public void Create_WithSkillOnly_SetsProficiencyAndExperienceDefaults()
    {
        var profileId = Guid.NewGuid();

        var skill = CandidateSkill.Create(profileId, skillId: 42);

        Assert.NotEqual(Guid.Empty, skill.Id);
        Assert.Equal(profileId, skill.CandidateProfileId);
        Assert.Equal(42, skill.SkillId);
        Assert.Null(skill.Proficiency);
        Assert.Equal(0, skill.ExperienceMonths);
        Assert.Null(skill.LastUsedDate);
        Assert.Equal(VerificationStatus.Unverified, skill.VerificationStatus);
        Assert.True(skill.CreatedAt <= DateTime.UtcNow);
        Assert.Null(skill.UpdatedAt);
    }

    [Fact]
    public void Create_WithProficiencyExperienceAndLastUsed_SetsAllValues()
    {
        var lastUsed = new DateOnly(2025, 6, 30);

        var skill = CandidateSkill.Create(
            Guid.NewGuid(),
            skillId: 7,
            proficiency: " advanced ",
            experienceMonths: 36,
            lastUsedDate: lastUsed,
            verificationStatus: VerificationStatus.Verified);

        Assert.Equal("ADVANCED", skill.Proficiency);
        Assert.Equal(36, skill.ExperienceMonths);
        Assert.Equal(lastUsed, skill.LastUsedDate);
        Assert.Equal(VerificationStatus.Verified, skill.VerificationStatus);
    }

    [Fact]
    public void MultipleSkills_ForSameProfile_AreIndependentRecords()
    {
        var profileId = Guid.NewGuid();

        var skills = new List<CandidateSkill>
        {
            CandidateSkill.Create(profileId, 1, "EXPERT", experienceMonths: 60),
            CandidateSkill.Create(profileId, 2, "INTERMEDIATE", experienceMonths: 24),
            CandidateSkill.Create(profileId, 3, "BEGINNER", experienceMonths: 3)
        };

        Assert.Equal(3, skills.Count);
        Assert.Equal(3, skills.Select(s => s.Id).Distinct().Count());
        Assert.All(skills, s => Assert.Equal(profileId, s.CandidateProfileId));
        Assert.Equal(new[] { 60, 24, 3 }, skills.Select(s => s.ExperienceMonths).ToArray());
        Assert.Equal(new[] { "EXPERT", "INTERMEDIATE", "BEGINNER" }, skills.Select(s => s.Proficiency).ToArray());
    }

    [Fact]
    public void SetProficiency_WithNull_ClearsProficiency()
    {
        var skill = CandidateSkill.Create(Guid.NewGuid(), 5, "EXPERT");

        skill.SetProficiency(null);

        Assert.Null(skill.Proficiency);
        Assert.NotNull(skill.UpdatedAt);
    }

    [Fact]
    public void UpdateExperience_ChangesTrackedValue()
    {
        var skill = CandidateSkill.Create(Guid.NewGuid(), 5, "BEGINNER");

        skill.UpdateExperience(18);

        Assert.Equal(18, skill.ExperienceMonths);
        Assert.NotNull(skill.UpdatedAt);
    }

    [Fact]
    public void SetLastUsedDate_UpdatesDate()
    {
        var skill = CandidateSkill.Create(Guid.NewGuid(), 5);

        skill.SetLastUsedDate(new DateOnly(2026, 1, 15));

        Assert.Equal(new DateOnly(2026, 1, 15), skill.LastUsedDate);
    }

    [Fact]
    public void SetVerificationStatus_UpdatesStatus()
    {
        var skill = CandidateSkill.Create(Guid.NewGuid(), 5);

        skill.SetVerificationStatus(VerificationStatus.Pending);

        Assert.Equal(VerificationStatus.Pending, skill.VerificationStatus);
    }

    [Fact]
    public void Create_WithEmptyCandidateProfileId_ThrowsArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            CandidateSkill.Create(Guid.Empty, skillId: 1));

        Assert.Equal("candidateProfileId", ex.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WithNonPositiveSkillId_ThrowsArgumentOutOfRangeException(long skillId)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateSkill.Create(Guid.NewGuid(), skillId));

        Assert.Equal("skillId", ex.ParamName);
    }

    [Fact]
    public void Create_WithNegativeExperienceMonths_ThrowsArgumentOutOfRangeException()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateSkill.Create(Guid.NewGuid(), 1, experienceMonths: -1));

        Assert.Equal("experienceMonths", ex.ParamName);
    }

    [Fact]
    public void UpdateExperience_WithNegativeValue_ThrowsAndKeepsPreviousValue()
    {
        var skill = CandidateSkill.Create(Guid.NewGuid(), 1, experienceMonths: 10);

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => skill.UpdateExperience(-5));

        Assert.Equal("experienceMonths", ex.ParamName);
        Assert.Equal(10, skill.ExperienceMonths);
    }

    [Fact]
    public void SetProficiency_WithOverlongValue_ThrowsArgumentOutOfRangeException()
    {
        var skill = CandidateSkill.Create(Guid.NewGuid(), 1, "EXPERT");

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => skill.SetProficiency(new string('A', 31)));

        Assert.Equal("proficiency", ex.ParamName);
        Assert.Equal("EXPERT", skill.Proficiency);
    }
}
