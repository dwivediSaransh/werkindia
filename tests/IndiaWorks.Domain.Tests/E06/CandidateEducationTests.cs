using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E06;
using Xunit;

namespace IndiaWorks.Domain.Tests.E06;

public sealed class CandidateEducationTests
{
    [Fact]
    public void Create_WithLevelOnly_SetsStructuredDefaults()
    {
        var profileId = Guid.NewGuid();

        var education = CandidateEducation.Create(profileId, "bachelor");

        Assert.NotEqual(Guid.Empty, education.Id);
        Assert.Equal(profileId, education.CandidateProfileId);
        Assert.Equal("BACHELOR", education.EducationLevelCode);
        Assert.Null(education.CourseCode);
        Assert.Null(education.FieldOfStudy);
        Assert.Null(education.Institution);
        Assert.Null(education.CompletionYear);
        Assert.False(education.IsHighest);
        Assert.Equal(VerificationStatus.Unverified, education.VerificationStatus);
        Assert.True(education.CreatedAt <= DateTime.UtcNow);
        Assert.Null(education.UpdatedAt);
    }

    [Fact]
    public void Create_WithFullStructuredValues_NormalisesAndStoresThem()
    {
        var education = CandidateEducation.Create(
            Guid.NewGuid(),
            " bachelor ",
            courseCode: " bsc-nursing ",
            fieldOfStudy: "  Nursing  ",
            institution: "  Government Medical College  ",
            completionYear: 2019,
            isHighest: true,
            verificationStatus: VerificationStatus.Verified);

        Assert.Equal("BACHELOR", education.EducationLevelCode);
        Assert.Equal("BSC-NURSING", education.CourseCode);
        Assert.Equal("Nursing", education.FieldOfStudy);
        Assert.Equal("Government Medical College", education.Institution);
        Assert.Equal(2019, education.CompletionYear);
        Assert.True(education.IsHighest);
        Assert.Equal(VerificationStatus.Verified, education.VerificationStatus);
    }

    [Fact]
    public void MultipleEducationRecords_ForSameProfile_AreIndependent()
    {
        var profileId = Guid.NewGuid();

        var records = new List<CandidateEducation>
        {
            CandidateEducation.Create(profileId, "SECONDARY", completionYear: 2012),
            CandidateEducation.Create(profileId, "HIGHER_SECONDARY", completionYear: 2014),
            CandidateEducation.Create(profileId, "BACHELOR", completionYear: 2018, isHighest: true)
        };

        Assert.Equal(3, records.Count);
        Assert.Equal(3, records.Select(r => r.Id).Distinct().Count());
        Assert.All(records, r => Assert.Equal(profileId, r.CandidateProfileId));
        Assert.Single(records, r => r.IsHighest);
        Assert.Equal(new int?[] { 2012, 2014, 2018 }, records.Select(r => r.CompletionYear).ToArray());
    }

    [Fact]
    public void MakeHighest_DemotesEveryOtherEducationRecord()
    {
        var profileId = Guid.NewGuid();
        var secondary = CandidateEducation.Create(profileId, "SECONDARY", isHighest: true);
        var bachelor = CandidateEducation.Create(profileId, "BACHELOR");
        var master = CandidateEducation.Create(profileId, "MASTER");

        bachelor.MakeHighest(new[] { secondary, bachelor, master });

        Assert.True(bachelor.IsHighest);
        Assert.False(secondary.IsHighest);
        Assert.False(master.IsHighest);
        Assert.NotNull(bachelor.UpdatedAt);
    }

    [Fact]
    public void ClearHighest_RemovesHighestFlag()
    {
        var education = CandidateEducation.Create(Guid.NewGuid(), "BACHELOR", isHighest: true);

        education.ClearHighest();

        Assert.False(education.IsHighest);
        Assert.NotNull(education.UpdatedAt);
    }

    [Fact]
    public void UpdateDetails_ReplacesStructuredValues()
    {
        var education = CandidateEducation.Create(Guid.NewGuid(), "SECONDARY", completionYear: 2012);

        education.UpdateDetails("MASTER", " mba ", " Business Administration ", " IIM ", 2021);

        Assert.Equal("MASTER", education.EducationLevelCode);
        Assert.Equal("MBA", education.CourseCode);
        Assert.Equal("Business Administration", education.FieldOfStudy);
        Assert.Equal("IIM", education.Institution);
        Assert.Equal(2021, education.CompletionYear);
        Assert.NotNull(education.UpdatedAt);
    }

    [Fact]
    public void SetCompletionYear_WithNull_ClearsYear()
    {
        var education = CandidateEducation.Create(Guid.NewGuid(), "BACHELOR", completionYear: 2018);

        education.SetCompletionYear(null);

        Assert.Null(education.CompletionYear);
    }

    [Fact]
    public void SetVerificationStatus_UpdatesStatus()
    {
        var education = CandidateEducation.Create(Guid.NewGuid(), "BACHELOR");

        education.SetVerificationStatus(VerificationStatus.Pending);

        Assert.Equal(VerificationStatus.Pending, education.VerificationStatus);
    }

    [Fact]
    public void Create_WithEmptyCandidateProfileId_ThrowsArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            CandidateEducation.Create(Guid.Empty, "BACHELOR"));

        Assert.Equal("candidateProfileId", ex.ParamName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithMissingEducationLevelCode_ThrowsArgumentException(string levelCode)
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            CandidateEducation.Create(Guid.NewGuid(), levelCode));

        Assert.Equal("educationLevelCode", ex.ParamName);
    }

    [Fact]
    public void Create_WithOverlongEducationLevelCode_ThrowsArgumentOutOfRangeException()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateEducation.Create(Guid.NewGuid(), new string('A', 31)));

        Assert.Equal("educationLevelCode", ex.ParamName);
    }

    [Theory]
    [InlineData(1949)]
    [InlineData(2101)]
    public void Create_WithOutOfRangeCompletionYear_ThrowsArgumentOutOfRangeException(int completionYear)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateEducation.Create(Guid.NewGuid(), "BACHELOR", completionYear: completionYear));

        Assert.Equal("completionYear", ex.ParamName);
    }

    [Fact]
    public void UpdateDetails_WithInvalidYear_ThrowsAndKeepsPreviousValues()
    {
        var education = CandidateEducation.Create(Guid.NewGuid(), "BACHELOR", completionYear: 2018);

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            education.UpdateDetails("MASTER", null, null, null, 1900));

        Assert.Equal("completionYear", ex.ParamName);
        Assert.Equal("BACHELOR", education.EducationLevelCode);
        Assert.Equal(2018, education.CompletionYear);
    }
}
