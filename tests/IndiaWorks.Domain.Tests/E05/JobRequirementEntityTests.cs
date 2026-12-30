using IndiaWorks.Domain.E05;
using Xunit;

namespace IndiaWorks.Domain.Tests.E05;

public sealed class JobSkillRequirementTests
{
    [Fact]
    public void Create_SetsProperties()
    {
        var req = JobSkillRequirement.Create(Guid.NewGuid(), 42, RequirementLevel.Required, ApplicationGate.Warn);

        Assert.Equal(42L, req.SkillId);
        Assert.Equal(RequirementLevel.Required, req.Level);
        Assert.Equal(ApplicationGate.Warn, req.ApplicationGate);
        Assert.NotEqual(default, req.Id);
    }

    [Fact]
    public void Create_DefaultsLevelAndGate()
    {
        var req = JobSkillRequirement.Create(Guid.NewGuid(), 42);

        Assert.Equal(RequirementLevel.Required, req.Level);
        Assert.Equal(ApplicationGate.Warn, req.ApplicationGate);
    }

    [Fact]
    public void Update_SetsProperties()
    {
        var req = JobSkillRequirement.Create(Guid.NewGuid(), 10);
        req.Update(20, RequirementLevel.Preferred, ApplicationGate.Block);

        Assert.Equal(20L, req.SkillId);
        Assert.Equal(RequirementLevel.Preferred, req.Level);
        Assert.Equal(ApplicationGate.Block, req.ApplicationGate);
    }

    [Fact]
    public void Minimums_AreNormalised_AndLegacyUpdatePreservesThem()
    {
        var requirement = JobSkillRequirement.Create(Guid.NewGuid(), 10,
            minProficiency: " intermediate ", minMonthsExperience: 12);

        requirement.Update(10, RequirementLevel.Preferred, ApplicationGate.Warn);

        Assert.Equal("INTERMEDIATE", requirement.MinProficiency);
        Assert.Equal(12, requirement.MinMonthsExperience);
        Assert.Throws<ArgumentOutOfRangeException>(() => requirement.SetMinimums("advanced", -1));
        Assert.Equal("INTERMEDIATE", requirement.MinProficiency);
        Assert.Equal(12, requirement.MinMonthsExperience);

        requirement.SetMinimums(null, null);
        Assert.Null(requirement.MinProficiency);
        Assert.Null(requirement.MinMonthsExperience);
    }
}

public sealed class JobLanguageRequirementTests
{
    [Fact]
    public void Create_SetsProperties()
    {
        var req = JobLanguageRequirement.Create(Guid.NewGuid(), "en", RequirementLevel.Required, ApplicationGate.Warn);

        Assert.Equal("EN", req.LanguageCode);
        Assert.Equal(RequirementLevel.Required, req.Level);
        Assert.Equal(ApplicationGate.Warn, req.ApplicationGate);
        Assert.NotEqual(default, req.Id);
    }

    [Fact]
    public void Create_NullOrWhitespaceLanguageCode_Throws()
    {
        var exception = Assert.ThrowsAny<ArgumentException>(() =>
            JobLanguageRequirement.Create(Guid.NewGuid(), null!));

        Assert.Equal("languageCode", exception.ParamName);
    }

    [Fact]
    public void Create_EmptyLanguageCode_Throws()
    {
        var exception = Assert.ThrowsAny<ArgumentException>(() =>
            JobLanguageRequirement.Create(Guid.NewGuid(), ""));

        Assert.Equal("languageCode", exception.ParamName);
    }

    [Fact]
    public void Update_SetsProperties()
    {
        var req = JobLanguageRequirement.Create(Guid.NewGuid(), "en");
        req.Update("fr", RequirementLevel.Optional, ApplicationGate.None);

        Assert.Equal("FR", req.LanguageCode);
        Assert.Equal(RequirementLevel.Optional, req.Level);
        Assert.Equal(ApplicationGate.None, req.ApplicationGate);
    }

    [Fact]
    public void Update_NullOrWhitespaceLanguageCode_Throws()
    {
        var req = JobLanguageRequirement.Create(Guid.NewGuid(), "en");

        var exception = Assert.ThrowsAny<ArgumentException>(() =>
            req.Update(null!, RequirementLevel.Required, ApplicationGate.Warn));

        Assert.Equal("languageCode", exception.ParamName);
    }

    [Fact]
    public void MinimumProficiency_IsNormalised_AndCanBeClearedExplicitly()
    {
        var requirement = JobLanguageRequirement.Create(Guid.NewGuid(), "mr",
            minProficiency: " fluent ");

        requirement.Update("mr", RequirementLevel.Preferred, ApplicationGate.Warn);
        Assert.Equal("FLUENT", requirement.MinProficiency);
        Assert.Throws<ArgumentOutOfRangeException>(() => requirement.SetMinimumProficiency(new string('x', 21)));
        Assert.Equal("FLUENT", requirement.MinProficiency);

        requirement.SetMinimumProficiency(null);
        Assert.Null(requirement.MinProficiency);
    }
}

public sealed class JobCredentialRequirementTests
{
    [Fact]
    public void Create_SetsProperties()
    {
        var req = JobCredentialRequirement.Create(Guid.NewGuid(), 7, RequirementLevel.Preferred, ApplicationGate.Warn);

        Assert.Equal(7L, req.CredentialTypeId);
        Assert.Equal(RequirementLevel.Preferred, req.Level);
        Assert.Equal(ApplicationGate.Warn, req.ApplicationGate);
        Assert.NotEqual(default, req.Id);
    }

    [Fact]
    public void Create_DefaultsLevelAndGate()
    {
        var req = JobCredentialRequirement.Create(Guid.NewGuid(), 7);

        Assert.Equal(RequirementLevel.Required, req.Level);
        Assert.Equal(ApplicationGate.Warn, req.ApplicationGate);
    }

    [Fact]
    public void Update_SetsProperties()
    {
        var req = JobCredentialRequirement.Create(Guid.NewGuid(), 7);
        req.Update(14, RequirementLevel.Optional, ApplicationGate.Block);

        Assert.Equal(14L, req.CredentialTypeId);
        Assert.Equal(RequirementLevel.Optional, req.Level);
        Assert.Equal(ApplicationGate.Block, req.ApplicationGate);
    }
}

public sealed class JobAssetRequirementTests
{
    [Fact]
    public void Create_SetsProperties()
    {
        var req = JobAssetRequirement.Create(Guid.NewGuid(), 3, RequirementLevel.Required, ApplicationGate.Warn);

        Assert.Equal(3L, req.AssetTypeId);
        Assert.Equal(RequirementLevel.Required, req.Level);
        Assert.Equal(ApplicationGate.Warn, req.ApplicationGate);
        Assert.NotEqual(default, req.Id);
    }

    [Fact]
    public void Create_DefaultsLevelAndGate()
    {
        var req = JobAssetRequirement.Create(Guid.NewGuid(), 3);

        Assert.Equal(RequirementLevel.Required, req.Level);
        Assert.Equal(ApplicationGate.Warn, req.ApplicationGate);
    }

    [Fact]
    public void Update_SetsProperties()
    {
        var req = JobAssetRequirement.Create(Guid.NewGuid(), 3);
        req.Update(9, RequirementLevel.Optional, ApplicationGate.Block);

        Assert.Equal(9L, req.AssetTypeId);
        Assert.Equal(RequirementLevel.Optional, req.Level);
        Assert.Equal(ApplicationGate.Block, req.ApplicationGate);
    }
}

public sealed class JobScheduleTests
{
    [Fact]
    public void Create_SetsProperties()
    {
        var schedule = JobSchedule.Create(
            Guid.NewGuid(),
            shiftStartTime: new TimeOnly(9, 0),
            shiftEndTime: new TimeOnly(17, 0),
            monday: true,
            tuesday: true,
            wednesday: true,
            thursday: true,
            friday: true,
            isNightShift: false,
            isRotational: false);

        Assert.NotEqual(default, schedule.Id);
        Assert.Equal(new TimeOnly(9, 0), schedule.ShiftStartTime);
        Assert.Equal(new TimeOnly(17, 0), schedule.ShiftEndTime);
        Assert.True(schedule.Monday);
        Assert.True(schedule.Tuesday);
        Assert.True(schedule.Wednesday);
        Assert.True(schedule.Thursday);
        Assert.True(schedule.Friday);
        Assert.False(schedule.Saturday);
        Assert.False(schedule.Sunday);
        Assert.False(schedule.IsNightShift);
        Assert.False(schedule.IsRotational);
        Assert.True(schedule.CreatedAt != default);
        Assert.Null(schedule.UpdatedAt);
    }

    [Fact]
    public void Create_DefaultsToFalseForWeekdaysAndFlags()
    {
        var schedule = JobSchedule.Create(Guid.NewGuid());

        Assert.False(schedule.Monday);
        Assert.False(schedule.Tuesday);
        Assert.False(schedule.Wednesday);
        Assert.False(schedule.Thursday);
        Assert.False(schedule.Friday);
        Assert.False(schedule.Saturday);
        Assert.False(schedule.Sunday);
        Assert.False(schedule.IsNightShift);
        Assert.False(schedule.IsRotational);
    }

    [Fact]
    public void Update_SetsProperties()
    {
        var schedule = JobSchedule.Create(Guid.NewGuid());
        schedule.Update(
            new TimeOnly(22, 0),
            new TimeOnly(6, 0),
            true, true, true, true, true, true, true,
            isNightShift: true,
            isRotational: true);

        Assert.Equal(new TimeOnly(22, 0), schedule.ShiftStartTime);
        Assert.Equal(new TimeOnly(6, 0), schedule.ShiftEndTime);
        Assert.True(schedule.IsNightShift);
        Assert.True(schedule.IsRotational);
        Assert.NotNull(schedule.UpdatedAt);
    }
}

public sealed class JobContactWindowTests
{
    [Fact]
    public void Create_SetsProperties()
    {
        var window = JobContactWindow.Create(
            Guid.NewGuid(),
            windowStartTime: new TimeOnly(8, 0),
            windowEndTime: new TimeOnly(20, 0),
            isCallAllowed: true,
            isWhatsappAllowed: true,
            isSmsAllowed: false);

        Assert.NotEqual(default, window.Id);
        Assert.Equal(new TimeOnly(8, 0), window.WindowStartTime);
        Assert.Equal(new TimeOnly(20, 0), window.WindowEndTime);
        Assert.True(window.IsCallAllowed);
        Assert.True(window.IsWhatsappAllowed);
        Assert.False(window.IsSmsAllowed);
        Assert.True(window.CreatedAt != default);
        Assert.Null(window.UpdatedAt);
    }

    [Fact]
    public void Create_DefaultsChannelsToFalse()
    {
        var window = JobContactWindow.Create(Guid.NewGuid());

        Assert.False(window.IsCallAllowed);
        Assert.False(window.IsWhatsappAllowed);
        Assert.False(window.IsSmsAllowed);
    }

    [Fact]
    public void Update_SetsProperties()
    {
        var window = JobContactWindow.Create(Guid.NewGuid());
        window.Update(
            new TimeOnly(9, 0),
            new TimeOnly(18, 0),
            isCallAllowed: false,
            isWhatsappAllowed: true,
            isSmsAllowed: true);

        Assert.Equal(new TimeOnly(9, 0), window.WindowStartTime);
        Assert.Equal(new TimeOnly(18, 0), window.WindowEndTime);
        Assert.False(window.IsCallAllowed);
        Assert.True(window.IsWhatsappAllowed);
        Assert.True(window.IsSmsAllowed);
        Assert.NotNull(window.UpdatedAt);
    }
}
