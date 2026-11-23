using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using Xunit;

namespace IndiaWorks.Domain.Tests.E06;

public sealed class CandidateWorkPreferenceTests
{
    [Fact]
    public void Create_WithNoPreferences_AllowsEmptyProgressiveRecord()
    {
        var profileId = Guid.NewGuid();

        var preference = CandidateWorkPreference.Create(profileId);

        Assert.NotEqual(Guid.Empty, preference.Id);
        Assert.Equal(profileId, preference.CandidateProfileId);
        Assert.Empty(preference.PreferredEngagementModes);
        Assert.Empty(preference.PreferredWorkModes);
        Assert.Empty(preference.PreferredShiftTypeCodes);
        Assert.Null(preference.ExpectedMonthlyMin);
        Assert.Null(preference.ExpectedMonthlyMax);
        Assert.Null(preference.NoticePeriodDays);
        Assert.Null(preference.AvailableFrom);
        Assert.Null(preference.WillingToRelocate);
        Assert.True(preference.CreatedAt <= DateTime.UtcNow);
        Assert.Null(preference.UpdatedAt);
    }

    [Fact]
    public void Create_WithFullPreferences_NormalisesAndStoresThem()
    {
        var preference = CandidateWorkPreference.Create(
            Guid.NewGuid(),
            preferredEngagementModes: [EngagementMode.FullTime, EngagementMode.Contract],
            preferredWorkModes: [WorkMode.Hybrid, WorkMode.Remote],
            preferredShiftTypeCodes: [" day ", "night"],
            expectedMonthlyMin: 25000.005m,
            expectedMonthlyMax: 45000m,
            noticePeriodDays: 30,
            availableFrom: new DateOnly(2026, 11, 1),
            willingToRelocate: true);

        Assert.Equal([EngagementMode.FullTime, EngagementMode.Contract], preference.PreferredEngagementModes);
        Assert.Equal([WorkMode.Hybrid, WorkMode.Remote], preference.PreferredWorkModes);
        Assert.Equal(["DAY", "NIGHT"], preference.PreferredShiftTypeCodes);
        Assert.Equal(25000.00m, preference.ExpectedMonthlyMin);
        Assert.Equal(45000m, preference.ExpectedMonthlyMax);
        Assert.Equal(30, preference.NoticePeriodDays);
        Assert.Equal(new DateOnly(2026, 11, 1), preference.AvailableFrom);
        Assert.True(preference.WillingToRelocate);
    }

    [Fact]
    public void Create_WithDuplicateModes_DeduplicatesPreservingOrder()
    {
        var preference = CandidateWorkPreference.Create(
            Guid.NewGuid(),
            preferredEngagementModes: [EngagementMode.FullTime, EngagementMode.FullTime, EngagementMode.PartTime],
            preferredWorkModes: [WorkMode.Remote, WorkMode.Remote],
            preferredShiftTypeCodes: ["DAY", "day"]);

        Assert.Equal([EngagementMode.FullTime, EngagementMode.PartTime], preference.PreferredEngagementModes);
        Assert.Equal([WorkMode.Remote], preference.PreferredWorkModes);
        Assert.Equal(["DAY"], preference.PreferredShiftTypeCodes);
    }

    [Fact]
    public void Create_WithEmptyCandidateProfileId_ThrowsArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() => CandidateWorkPreference.Create(Guid.Empty));

        Assert.Equal("candidateProfileId", ex.ParamName);
    }

    [Fact]
    public void Create_WithNegativeExpectedSalary_ThrowsArgumentOutOfRangeException()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateWorkPreference.Create(Guid.NewGuid(), expectedMonthlyMin: -1m));

        Assert.Equal("expectedMonthlyMin", ex.ParamName);
    }

    [Fact]
    public void Create_WithMinimumAboveMaximum_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            CandidateWorkPreference.Create(Guid.NewGuid(), expectedMonthlyMin: 50000m, expectedMonthlyMax: 40000m));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(366)]
    public void Create_WithOutOfRangeNoticePeriod_ThrowsArgumentOutOfRangeException(int noticePeriodDays)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateWorkPreference.Create(Guid.NewGuid(), noticePeriodDays: noticePeriodDays));

        Assert.Equal("noticePeriodDays", ex.ParamName);
    }

    [Fact]
    public void Create_WithUndefinedEngagementMode_ThrowsArgumentOutOfRangeException()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateWorkPreference.Create(Guid.NewGuid(), preferredEngagementModes: [(EngagementMode)99]));

        Assert.Equal("preferredEngagementModes", ex.ParamName);
    }

    [Fact]
    public void Create_WithOverlongShiftTypeCode_ThrowsArgumentOutOfRangeException()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateWorkPreference.Create(Guid.NewGuid(), preferredShiftTypeCodes: [new string('A', 31)]));

        Assert.Equal("preferredShiftTypeCodes", ex.ParamName);
    }

    [Fact]
    public void Update_ReplacesWholeRecord()
    {
        var preference = CandidateWorkPreference.Create(
            Guid.NewGuid(),
            preferredEngagementModes: [EngagementMode.FullTime],
            expectedMonthlyMin: 20000m);

        preference.Update(
            [EngagementMode.PartTime],
            [WorkMode.Onsite],
            ["EVENING"],
            expectedMonthlyMin: 18000m,
            expectedMonthlyMax: 26000m,
            noticePeriodDays: 15,
            availableFrom: new DateOnly(2026, 12, 1),
            willingToRelocate: false);

        Assert.Equal([EngagementMode.PartTime], preference.PreferredEngagementModes);
        Assert.Equal([WorkMode.Onsite], preference.PreferredWorkModes);
        Assert.Equal(["EVENING"], preference.PreferredShiftTypeCodes);
        Assert.Equal(18000m, preference.ExpectedMonthlyMin);
        Assert.Equal(26000m, preference.ExpectedMonthlyMax);
        Assert.Equal(15, preference.NoticePeriodDays);
        Assert.Equal(new DateOnly(2026, 12, 1), preference.AvailableFrom);
        Assert.False(preference.WillingToRelocate);
        Assert.NotNull(preference.UpdatedAt);
    }

    [Fact]
    public void Update_WithInvalidRange_ThrowsAndKeepsPreviousValues()
    {
        var preference = CandidateWorkPreference.Create(
            Guid.NewGuid(),
            preferredEngagementModes: [EngagementMode.FullTime],
            expectedMonthlyMin: 20000m,
            expectedMonthlyMax: 30000m);

        Assert.Throws<ArgumentException>(() => preference.Update(
            [EngagementMode.PartTime],
            null,
            null,
            40000m,
            30000m,
            null,
            null,
            null));

        Assert.Equal([EngagementMode.FullTime], preference.PreferredEngagementModes);
        Assert.Equal(20000m, preference.ExpectedMonthlyMin);
        Assert.Equal(30000m, preference.ExpectedMonthlyMax);
        Assert.Null(preference.UpdatedAt);
    }

    [Fact]
    public void SetExpectedMonthlyRange_WithBothBoundsNull_ClearsSalary()
    {
        var preference = CandidateWorkPreference.Create(
            Guid.NewGuid(),
            expectedMonthlyMin: 20000m,
            expectedMonthlyMax: 30000m);

        preference.SetExpectedMonthlyRange(null, null);

        Assert.Null(preference.ExpectedMonthlyMin);
        Assert.Null(preference.ExpectedMonthlyMax);
    }

    [Fact]
    public void SetWillingToRelocate_WithNull_LeavesRelocationUndeclared()
    {
        var preference = CandidateWorkPreference.Create(Guid.NewGuid(), willingToRelocate: true);

        preference.SetWillingToRelocate(null);

        Assert.Null(preference.WillingToRelocate);
        Assert.NotNull(preference.UpdatedAt);
    }

    [Fact]
    public void SetPreferredShiftTypeCodes_WithNull_ClearsShiftPreferences()
    {
        var preference = CandidateWorkPreference.Create(
            Guid.NewGuid(),
            preferredShiftTypeCodes: ["DAY"]);

        preference.SetPreferredShiftTypeCodes(null);

        Assert.Empty(preference.PreferredShiftTypeCodes);
    }

    [Fact]
    public void SetNoticePeriodDays_WithBoundaryValues_IsAccepted()
    {
        var preference = CandidateWorkPreference.Create(Guid.NewGuid());

        preference.SetNoticePeriodDays(0);
        Assert.Equal(0, preference.NoticePeriodDays);

        preference.SetNoticePeriodDays(365);
        Assert.Equal(365, preference.NoticePeriodDays);

        preference.SetNoticePeriodDays(null);
        Assert.Null(preference.NoticePeriodDays);
    }
}
