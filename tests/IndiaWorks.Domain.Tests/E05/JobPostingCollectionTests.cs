using IndiaWorks.Domain.E05;
using Xunit;

namespace IndiaWorks.Domain.Tests.E05;

public sealed class JobPostingCollectionTests
{
    private readonly Guid _jobPostingId = Guid.NewGuid();

    [Fact]
    public void CreateJobSkillRequirement_SetsProperties()
    {
        var req = JobSkillRequirement.Create(_jobPostingId, 42, RequirementLevel.Required, ApplicationGate.Warn);

        Assert.Equal(_jobPostingId, req.JobPostingId);
        Assert.Equal(42L, req.SkillId);
        Assert.Equal(RequirementLevel.Required, req.Level);
        Assert.Equal(ApplicationGate.Warn, req.ApplicationGate);
        Assert.NotEqual(default, req.Id);
    }

    [Fact]
    public void CreateJobLanguageRequirement_SetsProperties()
    {
        var req = JobLanguageRequirement.Create(_jobPostingId, "en", RequirementLevel.Required, ApplicationGate.Warn);

        Assert.Equal(_jobPostingId, req.JobPostingId);
        Assert.Equal("EN", req.LanguageCode);
        Assert.Equal(RequirementLevel.Required, req.Level);
        Assert.Equal(ApplicationGate.Warn, req.ApplicationGate);
    }

    [Fact]
    public void CreateJobCredentialRequirement_SetsProperties()
    {
        var req = JobCredentialRequirement.Create(_jobPostingId, 7, RequirementLevel.Preferred, ApplicationGate.Block);

        Assert.Equal(_jobPostingId, req.JobPostingId);
        Assert.Equal(7L, req.CredentialTypeId);
        Assert.Equal(RequirementLevel.Preferred, req.Level);
        Assert.Equal(ApplicationGate.Block, req.ApplicationGate);
    }

    [Fact]
    public void CreateJobAssetRequirement_SetsProperties()
    {
        var req = JobAssetRequirement.Create(_jobPostingId, 3, RequirementLevel.Optional, ApplicationGate.None);

        Assert.Equal(_jobPostingId, req.JobPostingId);
        Assert.Equal(3L, req.AssetTypeId);
        Assert.Equal(RequirementLevel.Optional, req.Level);
        Assert.Equal(ApplicationGate.None, req.ApplicationGate);
    }

    [Fact]
    public void CreateJobExperienceRequirement_SetsProperties()
    {
        var req = JobExperienceRequirement.Create(_jobPostingId, "Years of experience", 2, 10, RequirementLevel.Required, ApplicationGate.Block);

        Assert.Equal(_jobPostingId, req.JobPostingId);
        Assert.Equal("Years of experience", req.Policy);
        Assert.Equal(2, req.MinMonths);
        Assert.Equal(10, req.MaxMonths);
        Assert.Equal(RequirementLevel.Required, req.Level);
        Assert.Equal(ApplicationGate.Block, req.ApplicationGate);
    }

    [Fact]
    public void CreateJobEducationRequirement_SetsProperties()
    {
        var req = JobEducationRequirement.Create(_jobPostingId, "BS", "Computer Science", RequirementLevel.Preferred, ApplicationGate.Warn);

        Assert.Equal(_jobPostingId, req.JobPostingId);
        Assert.Equal("BS", req.EducationLevelCode);
        Assert.Equal("Computer Science", req.CourseCode);
        Assert.Equal(RequirementLevel.Preferred, req.Level);
        Assert.Equal(ApplicationGate.Warn, req.ApplicationGate);
    }

    [Fact]
    public void CreateJobSchedule_SetsProperties()
    {
        var schedule = JobSchedule.Create(
            _jobPostingId,
            shiftStartTime: new TimeOnly(9, 0),
            shiftEndTime: new TimeOnly(17, 0),
            monday: true, tuesday: true, wednesday: true, thursday: true, friday: true,
            isNightShift: false, isRotational: false);

        Assert.Equal(_jobPostingId, schedule.JobPostingId);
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
    public void CreateJobContactWindow_SetsProperties()
    {
        var window = JobContactWindow.Create(
            _jobPostingId,
            windowStartTime: new TimeOnly(8, 0),
            windowEndTime: new TimeOnly(20, 0),
            isCallAllowed: true,
            isWhatsappAllowed: true,
            isSmsAllowed: false);

        Assert.Equal(_jobPostingId, window.JobPostingId);
        Assert.Equal(new TimeOnly(8, 0), window.WindowStartTime);
        Assert.Equal(new TimeOnly(20, 0), window.WindowEndTime);
        Assert.True(window.IsCallAllowed);
        Assert.True(window.IsWhatsappAllowed);
        Assert.False(window.IsSmsAllowed);
        Assert.True(window.CreatedAt != default);
        Assert.Null(window.UpdatedAt);
    }

    [Fact]
    public void CreateJobScreeningQuestion_SetsProperties()
    {
        var question = JobScreeningQuestion.Create(_jobPostingId, "Do you have experience?", isRequired: true, displayOrder: 1);

        Assert.Equal(_jobPostingId, question.JobPostingId);
        Assert.Equal("Do you have experience?", question.QuestionText);
        Assert.True(question.IsRequired);
        Assert.Equal(1, question.DisplayOrder);
        Assert.Null(question.Options);
        Assert.Null(question.Gate);
        Assert.True(question.CreatedAt != default);
        Assert.Null(question.UpdatedAt);
    }

    [Fact]
    public void CreateCompensationPackage_SetsProperties()
    {
        var compensation = CompensationPackage.Create(
            _jobPostingId, CurrencyCode.INR, PayFrequency.Monthly,
            grossMinAmount: 30000, grossMaxAmount: 50000);

        Assert.Equal(_jobPostingId, compensation.JobPostingId);
        Assert.Equal(CurrencyCode.INR, compensation.Currency);
        Assert.Equal(PayFrequency.Monthly, compensation.PayFrequency);
        Assert.Equal(30000, compensation.GrossMinAmount);
        Assert.Equal(50000, compensation.GrossMaxAmount);
        Assert.True(compensation.CreatedAt != default);
    }

    [Fact]
    public void CreateBonusComponent_SetsProperties()
    {
        var bonus = BonusComponent.Create(_jobPostingId, "Bonus", "Performance bonus", percentOfGross: 10.5m);

        Assert.Equal(_jobPostingId, bonus.CompensationPackageId);
        Assert.Equal("Bonus", bonus.Type);
        Assert.Equal("Performance bonus", bonus.Description);
        Assert.Equal(10.5m, bonus.PercentOfGross);
        Assert.Null(bonus.Amount);
    }

    [Fact]
    public void CreateBonusComponent_FixedAmount_SetsProperties()
    {
        var bonus = BonusComponent.Create(_jobPostingId, "Incentive", "Signing bonus", amount: 5000m);

        Assert.Equal("Incentive", bonus.Type);
        Assert.Equal(5000m, bonus.Amount);
        Assert.Null(bonus.PercentOfGross);
    }

    [Fact]
    public void CreateJobBenefit_SetsProperties()
    {
        var benefit = JobBenefit.Create(_jobPostingId, Guid.NewGuid());

        Assert.Equal(_jobPostingId, benefit.JobPostingId);
        Assert.NotEqual(default, benefit.Id);
    }

    [Fact]
    public void CreateJobLocation_SetsProperties()
    {
        var location = JobLocation.Create(
            _jobPostingId,
            geographyId: Guid.NewGuid(),
            addressLine1: "123 Main St",
            postalCode: "110001",
            latitude: 28.6m,
            longitude: 77.2m,
            candidateRadiusKm: 10,
            isPrimary: true);

        Assert.Equal(_jobPostingId, location.JobPostingId);
        Assert.NotNull(location.GeographyId);
        Assert.Equal("123 Main St", location.AddressLine1);
        Assert.Equal("110001", location.PostalCode);
        Assert.Equal(28.6m, location.Latitude);
        Assert.Equal(77.2m, location.Longitude);
        Assert.Equal(10, location.CandidateRadiusKm);
        Assert.True(location.IsPrimary);
        Assert.True(location.CreatedAt != default);
    }

    [Fact]
    public void JobSchedule_Update_SetsProperties()
    {
        var schedule = JobSchedule.Create(_jobPostingId);
        schedule.Update(
            new TimeOnly(22, 0), new TimeOnly(6, 0),
            true, true, true, true, true, true, true,
            isNightShift: true, isRotational: true);

        Assert.Equal(new TimeOnly(22, 0), schedule.ShiftStartTime);
        Assert.True(schedule.IsNightShift);
        Assert.NotNull(schedule.UpdatedAt);
    }

    [Fact]
    public void JobContactWindow_Update_SetsProperties()
    {
        var window = JobContactWindow.Create(_jobPostingId);
        window.Update(
            new TimeOnly(9, 0), new TimeOnly(18, 0),
            isCallAllowed: false, isWhatsappAllowed: true, isSmsAllowed: true);

        Assert.Equal(new TimeOnly(9, 0), window.WindowStartTime);
        Assert.False(window.IsCallAllowed);
        Assert.NotNull(window.UpdatedAt);
    }

    [Fact]
    public void JobSkillRequirement_Update_SetsProperties()
    {
        var req = JobSkillRequirement.Create(_jobPostingId, 10);
        req.Update(20, RequirementLevel.Preferred, ApplicationGate.Block);

        Assert.Equal(20L, req.SkillId);
        Assert.Equal(RequirementLevel.Preferred, req.Level);
        Assert.Equal(ApplicationGate.Block, req.ApplicationGate);
    }

    [Fact]
    public void JobLanguageRequirement_Update_SetsProperties()
    {
        var req = JobLanguageRequirement.Create(_jobPostingId, "en");
        req.Update("fr", RequirementLevel.Optional, ApplicationGate.None);

        Assert.Equal("FR", req.LanguageCode);
        Assert.Equal(RequirementLevel.Optional, req.Level);
        Assert.Equal(ApplicationGate.None, req.ApplicationGate);
    }

    [Fact]
    public void CompensationPackage_Update_SetsProperties()
    {
        var compensation = CompensationPackage.Create(_jobPostingId, CurrencyCode.INR, PayFrequency.Monthly, grossMinAmount: 30000, grossMaxAmount: 50000);
        compensation.Update(CurrencyCode.USD, PayFrequency.Monthly, fixedGrossAmount: 40000, grossMinAmount: 60000, grossMaxAmount: 80000, inHandAmount: 55000);

        Assert.Equal(CurrencyCode.USD, compensation.Currency);
        Assert.Equal(PayFrequency.Monthly, compensation.PayFrequency);
        Assert.Equal(40000, compensation.FixedGrossAmount);
        Assert.Equal(60000, compensation.GrossMinAmount);
        Assert.Equal(80000, compensation.GrossMaxAmount);
        Assert.Equal(55000, compensation.InHandAmount);
        Assert.NotNull(compensation.UpdatedAt);
    }

    [Fact]
    public void JobExperienceRequirement_Update_SetsProperties()
    {
        var req = JobExperienceRequirement.Create(_jobPostingId, "Experience", 1, 5);
        req.Update("Updated policy", 2, 8, RequirementLevel.Preferred, ApplicationGate.Warn);

        Assert.Equal("Updated policy", req.Policy);
        Assert.Equal(2, req.MinMonths);
        Assert.Equal(8, req.MaxMonths);
        Assert.Equal(RequirementLevel.Preferred, req.Level);
        Assert.Equal(ApplicationGate.Warn, req.ApplicationGate);
    }

    [Fact]
    public void JobEducationRequirement_Update_SetsProperties()
    {
        var req = JobEducationRequirement.Create(_jobPostingId, "BS", "CS");
        req.Update("MS", "AI", RequirementLevel.Required, ApplicationGate.Block);

        Assert.Equal("MS", req.EducationLevelCode);
        Assert.Equal("AI", req.CourseCode);
        Assert.Equal(RequirementLevel.Required, req.Level);
        Assert.Equal(ApplicationGate.Block, req.ApplicationGate);
    }

    [Fact]
    public void JobScreeningQuestion_Update_SetsProperties()
    {
        var question = JobScreeningQuestion.Create(_jobPostingId, "Original question");
        question.Update("Updated question", isRequired: true, options: "A,B,C", gate: "BLOCK", displayOrder: 5);

        Assert.Equal("Updated question", question.QuestionText);
        Assert.True(question.IsRequired);
        Assert.Equal("A,B,C", question.Options);
        Assert.Equal("BLOCK", question.Gate);
        Assert.Equal(5, question.DisplayOrder);
        Assert.NotNull(question.UpdatedAt);
    }
}