using IndiaWorks.Domain.E06;
using Xunit;

namespace IndiaWorks.Domain.Tests.E06;

public sealed class CandidateLocationPreferenceTests
{
    [Fact]
    public void Create_WithGeographyOnly_UsesHighestPriorityAndNoRadius()
    {
        var profileId = Guid.NewGuid();
        var geographyId = Guid.NewGuid();

        var preference = CandidateLocationPreference.Create(profileId, geographyId);

        Assert.NotEqual(Guid.Empty, preference.Id);
        Assert.Equal(profileId, preference.CandidateProfileId);
        Assert.Equal(geographyId, preference.GeographyId);
        Assert.Null(preference.RadiusKm);
        Assert.Equal(1, preference.Priority);
        Assert.False(preference.IsCurrentLocation);
        Assert.Null(preference.WillingToRelocateHere);
        Assert.True(preference.CreatedAt <= DateTime.UtcNow);
        Assert.Null(preference.UpdatedAt);
    }

    [Fact]
    public void Create_WithFullValues_NormalisesRadius()
    {
        var preference = CandidateLocationPreference.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            radiusKm: 25.456m,
            priority: 3,
            isCurrentLocation: true,
            willingToRelocateHere: true);

        Assert.Equal(25.46m, preference.RadiusKm);
        Assert.Equal(3, preference.Priority);
        Assert.True(preference.IsCurrentLocation);
        Assert.True(preference.WillingToRelocateHere);
    }

    [Fact]
    public void Create_WithEmptyCandidateProfileId_ThrowsArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            CandidateLocationPreference.Create(Guid.Empty, Guid.NewGuid()));

        Assert.Equal("candidateProfileId", ex.ParamName);
    }

    [Fact]
    public void Create_WithEmptyGeographyId_ThrowsArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            CandidateLocationPreference.Create(Guid.NewGuid(), Guid.Empty));

        Assert.Equal("geographyId", ex.ParamName);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(501)]
    public void Create_WithOutOfRangeRadius_ThrowsArgumentOutOfRangeException(decimal radiusKm)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateLocationPreference.Create(Guid.NewGuid(), Guid.NewGuid(), radiusKm: radiusKm));

        Assert.Equal("radiusKm", ex.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void Create_WithNonPositivePriority_ThrowsArgumentOutOfRangeException(int priority)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateLocationPreference.Create(Guid.NewGuid(), Guid.NewGuid(), priority: priority));

        Assert.Equal("priority", ex.ParamName);
    }

    [Fact]
    public void MarkAsCurrentLocation_DemotesEveryOtherPreference()
    {
        var profileId = Guid.NewGuid();
        var current = CandidateLocationPreference.Create(profileId, Guid.NewGuid(), isCurrentLocation: true);
        var other = CandidateLocationPreference.Create(profileId, Guid.NewGuid());
        var third = CandidateLocationPreference.Create(profileId, Guid.NewGuid());

        other.MarkAsCurrentLocation([current, other, third]);

        Assert.True(other.IsCurrentLocation);
        Assert.False(current.IsCurrentLocation);
        Assert.False(third.IsCurrentLocation);
        Assert.NotNull(other.UpdatedAt);
    }

    [Fact]
    public void ClearCurrentLocation_RemovesFlag()
    {
        var preference = CandidateLocationPreference.Create(Guid.NewGuid(), Guid.NewGuid(), isCurrentLocation: true);

        preference.ClearCurrentLocation();

        Assert.False(preference.IsCurrentLocation);
        Assert.NotNull(preference.UpdatedAt);
    }

    [Fact]
    public void Update_ReplacesRadiusPriorityAndRelocation()
    {
        var preference = CandidateLocationPreference.Create(
            Guid.NewGuid(), Guid.NewGuid(), radiusKm: 10m, priority: 1, willingToRelocateHere: false);

        preference.Update(radiusKm: 40.5m, priority: 2, willingToRelocateHere: true);

        Assert.Equal(40.5m, preference.RadiusKm);
        Assert.Equal(2, preference.Priority);
        Assert.True(preference.WillingToRelocateHere);
        Assert.NotNull(preference.UpdatedAt);
    }

    [Fact]
    public void Update_WithInvalidRadius_ThrowsAndKeepsPreviousValues()
    {
        var preference = CandidateLocationPreference.Create(
            Guid.NewGuid(), Guid.NewGuid(), radiusKm: 10m, priority: 2);

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            preference.Update(radiusKm: 900m, priority: 5, willingToRelocateHere: true));

        Assert.Equal("radiusKm", ex.ParamName);
        Assert.Equal(10m, preference.RadiusKm);
        Assert.Equal(2, preference.Priority);
        Assert.Null(preference.WillingToRelocateHere);
        Assert.Null(preference.UpdatedAt);
    }

    [Fact]
    public void MultipleLocationPreferences_ForSameProfile_AreIndependent()
    {
        var profileId = Guid.NewGuid();
        var city = Guid.NewGuid();
        var locality = Guid.NewGuid();

        var records = new List<CandidateLocationPreference>
        {
            CandidateLocationPreference.Create(profileId, city, radiusKm: 30m, priority: 1, isCurrentLocation: true),
            CandidateLocationPreference.Create(profileId, locality, radiusKm: 5m, priority: 2)
        };

        Assert.Equal(2, records.Select(r => r.Id).Distinct().Count());
        Assert.All(records, r => Assert.Equal(profileId, r.CandidateProfileId));
        Assert.Single(records, r => r.IsCurrentLocation);
        Assert.Equal([1, 2], records.Select(r => r.Priority).ToArray());
    }
}
