using IndiaWorks.Domain.E06;
using Xunit;

namespace IndiaWorks.Domain.Tests.E06;

public sealed class CandidateProfileTests
{
    [Fact]
    public void Create_WithValidUserAccountId_SetsPropertiesCorrectly()
    {
        var userAccountId = Guid.NewGuid();

        var profile = CandidateProfile.Create(userAccountId);

        Assert.NotEqual(Guid.Empty, profile.Id);
        Assert.Equal(userAccountId, profile.UserAccountId);
        Assert.Null(profile.DisplayName);
        Assert.Equal(CandidateProfileStatus.Active, profile.ProfileStatus);
        Assert.Equal(CandidateVisibilityStatus.Limited, profile.VisibilityStatus);
        Assert.True(profile.CreatedAt <= DateTime.UtcNow);
    }

    [Fact]
    public void Create_WithDisplayName_SetsTrimmedDisplayName()
    {
        var profile = CandidateProfile.Create(Guid.NewGuid(), "  John Doe  ");

        Assert.Equal("John Doe", profile.DisplayName);
    }

    [Fact]
    public void Create_WithEmptyUserAccountId_ThrowsArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            CandidateProfile.Create(Guid.Empty));
        Assert.Equal("userAccountId", ex.ParamName);
    }

    [Fact]
    public void Create_WithNullDisplayName_SetsNull()
    {
        var profile = CandidateProfile.Create(Guid.NewGuid(), null);

        Assert.Null(profile.DisplayName);
    }

    [Fact]
    public void Create_WithWhitespaceDisplayName_SetsNull()
    {
        var profile = CandidateProfile.Create(Guid.NewGuid(), "   ");

        Assert.Null(profile.DisplayName);
    }

    [Fact]
    public void UpdateDisplayName_WithValidValue_SetsTrimmedValue()
    {
        var profile = CandidateProfile.Create(Guid.NewGuid());

        profile.UpdateDisplayName("  Jane Smith  ");

        Assert.Equal("Jane Smith", profile.DisplayName);
    }

    [Fact]
    public void SetVisibility_Discoverable_SetsStatus()
    {
        var profile = CandidateProfile.Create(Guid.NewGuid());

        profile.SetVisibility(CandidateVisibilityStatus.Discoverable);

        Assert.Equal(CandidateVisibilityStatus.Discoverable, profile.VisibilityStatus);
    }

    [Fact]
    public void SetStatus_Inactive_SetsStatus()
    {
        var profile = CandidateProfile.Create(Guid.NewGuid());

        profile.SetStatus(CandidateProfileStatus.Inactive);

        Assert.Equal(CandidateProfileStatus.Inactive, profile.ProfileStatus);
    }
}
