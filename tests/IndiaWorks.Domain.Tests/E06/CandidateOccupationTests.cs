using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E06;
using Xunit;

namespace IndiaWorks.Domain.Tests.E06;

public sealed class CandidateOccupationTests
{
    [Fact]
    public void Create_WithValidValues_SetsPropertiesAndDefaults()
    {
        var profileId = Guid.NewGuid();

        var occupation = CandidateOccupation.Create(profileId, roleId: 42);

        Assert.NotEqual(Guid.Empty, occupation.Id);
        Assert.Equal(profileId, occupation.CandidateProfileId);
        Assert.Equal(42, occupation.RoleId);
        Assert.Null(occupation.SpecialisationId);
        Assert.False(occupation.IsPrimary);
        Assert.False(occupation.IsCurrent);
        Assert.Equal(0, occupation.ExperienceMonths);
        Assert.Equal(VerificationStatus.Unverified, occupation.VerificationStatus);
        Assert.True(occupation.CreatedAt <= DateTime.UtcNow);
        Assert.Null(occupation.UpdatedAt);
    }

    [Fact]
    public void Create_WithSpecialisationExperienceAndFlags_SetsAllValues()
    {
        var occupation = CandidateOccupation.Create(
            Guid.NewGuid(),
            roleId: 7,
            specialisationId: 12,
            experienceMonths: 36,
            isPrimary: true,
            isCurrent: true,
            verificationStatus: VerificationStatus.Verified);

        Assert.Equal(12, occupation.SpecialisationId);
        Assert.Equal(36, occupation.ExperienceMonths);
        Assert.True(occupation.IsPrimary);
        Assert.True(occupation.IsCurrent);
        Assert.Equal(VerificationStatus.Verified, occupation.VerificationStatus);
    }

    [Fact]
    public void MultipleOccupations_ForSameProfile_AreIndependentRecords()
    {
        var profileId = Guid.NewGuid();

        var occupations = new List<CandidateOccupation>
        {
            CandidateOccupation.Create(profileId, roleId: 1, experienceMonths: 24, isPrimary: true, isCurrent: true),
            CandidateOccupation.Create(profileId, roleId: 2, specialisationId: 5, experienceMonths: 12, isCurrent: false),
            CandidateOccupation.Create(profileId, roleId: 3, experienceMonths: 6, isCurrent: false)
        };

        Assert.Equal(3, occupations.Count);
        Assert.Equal(3, occupations.Select(o => o.Id).Distinct().Count());
        Assert.All(occupations, o => Assert.Equal(profileId, o.CandidateProfileId));
        Assert.Single(occupations, o => o.IsPrimary);
        Assert.Single(occupations, o => o.IsCurrent);
        Assert.Equal(new[] { 24, 12, 6 }, occupations.Select(o => o.ExperienceMonths).ToArray());
    }

    [Fact]
    public void MakePrimary_DemotesEveryOtherOccupation()
    {
        var profileId = Guid.NewGuid();
        var primary = CandidateOccupation.Create(profileId, roleId: 1, isPrimary: true);
        var secondary = CandidateOccupation.Create(profileId, roleId: 2);
        var third = CandidateOccupation.Create(profileId, roleId: 3);

        secondary.MakePrimary(new[] { primary, secondary, third });

        Assert.True(secondary.IsPrimary);
        Assert.False(primary.IsPrimary);
        Assert.False(third.IsPrimary);
        Assert.NotNull(secondary.UpdatedAt);
    }

    [Fact]
    public void MakeSecondary_ClearsPrimaryFlag()
    {
        var occupation = CandidateOccupation.Create(Guid.NewGuid(), roleId: 1, isPrimary: true);

        occupation.MakeSecondary();

        Assert.False(occupation.IsPrimary);
        Assert.NotNull(occupation.UpdatedAt);
    }

    [Fact]
    public void SetCurrent_AndUpdateExperience_ChangeTrackedValues()
    {
        var occupation = CandidateOccupation.Create(Guid.NewGuid(), roleId: 1);

        occupation.SetCurrent(true);
        occupation.UpdateExperience(18);

        Assert.True(occupation.IsCurrent);
        Assert.Equal(18, occupation.ExperienceMonths);
        Assert.NotNull(occupation.UpdatedAt);
    }

    [Fact]
    public void SetVerificationStatus_UpdatesStatus()
    {
        var occupation = CandidateOccupation.Create(Guid.NewGuid(), roleId: 1);

        occupation.SetVerificationStatus(VerificationStatus.Pending);

        Assert.Equal(VerificationStatus.Pending, occupation.VerificationStatus);
    }

    [Fact]
    public void Create_WithEmptyCandidateProfileId_ThrowsArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            CandidateOccupation.Create(Guid.Empty, roleId: 1));
        Assert.Equal("candidateProfileId", ex.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_WithNonPositiveRoleId_ThrowsArgumentOutOfRangeException(long roleId)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateOccupation.Create(Guid.NewGuid(), roleId));
        Assert.Equal("roleId", ex.ParamName);
    }

    [Fact]
    public void Create_WithNegativeExperienceMonths_ThrowsArgumentOutOfRangeException()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateOccupation.Create(Guid.NewGuid(), roleId: 1, experienceMonths: -1));
        Assert.Equal("experienceMonths", ex.ParamName);
    }

    [Fact]
    public void Create_WithNonPositiveSpecialisationId_ThrowsArgumentOutOfRangeException()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateOccupation.Create(Guid.NewGuid(), roleId: 1, specialisationId: 0));
        Assert.Equal("specialisationId", ex.ParamName);
    }

    [Fact]
    public void UpdateExperience_WithNegativeValue_ThrowsAndKeepsPreviousValue()
    {
        var occupation = CandidateOccupation.Create(Guid.NewGuid(), roleId: 1, experienceMonths: 10);

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => occupation.UpdateExperience(-5));

        Assert.Equal("experienceMonths", ex.ParamName);
        Assert.Equal(10, occupation.ExperienceMonths);
    }

    [Fact]
    public void SetSpecialisation_WithNull_ClearsSpecialisation()
    {
        var occupation = CandidateOccupation.Create(Guid.NewGuid(), roleId: 1, specialisationId: 9);

        occupation.SetSpecialisation(null);

        Assert.Null(occupation.SpecialisationId);
    }
}
