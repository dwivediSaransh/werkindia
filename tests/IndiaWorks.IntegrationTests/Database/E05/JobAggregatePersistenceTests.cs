using IndiaWorks.Domain.E05;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E05;

/// <summary>
/// Integration tests for Job aggregate persistence using EF Core.
/// Uses in-memory database for deterministic, fast tests without Docker dependency.
/// </summary>
public sealed class JobAggregatePersistenceTests
{
    private AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: $"JobAggregateTest_{Guid.NewGuid():N}")
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task JobPosting_WithAllChildEntities_PersistsAndRetrieves()
    {
        await using var context = CreateContext();

        var jobPosting = JobPosting.Create(
            organisationId: Guid.NewGuid(),
            title: "Senior Engineer",
            description: "Build scalable systems",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 5,
            urgency: Urgency.High);

        context.JobPostings.Add(jobPosting);
        context.JobPostingRoles.Add(JobPostingRole.Create(jobPosting.Id, roleId: 1));
        context.JobSkillRequirements.Add(JobSkillRequirement.Create(jobPosting.Id, 42, RequirementLevel.Required, ApplicationGate.Warn));
        context.JobLanguageRequirements.Add(JobLanguageRequirement.Create(jobPosting.Id, "en", RequirementLevel.Required, ApplicationGate.Warn));
        context.JobCredentialRequirements.Add(JobCredentialRequirement.Create(jobPosting.Id, 7, RequirementLevel.Preferred, ApplicationGate.Block));
        context.JobAssetRequirements.Add(JobAssetRequirement.Create(jobPosting.Id, 3, RequirementLevel.Optional, ApplicationGate.None));
        context.JobExperienceRequirements.Add(JobExperienceRequirement.Create(jobPosting.Id, "Experience", 2, 10));
        context.JobEducationRequirements.Add(JobEducationRequirement.Create(jobPosting.Id, "BS", "Computer Science"));
        context.JobSchedules.Add(JobSchedule.Create(jobPosting.Id, shiftStartTime: new TimeOnly(9, 0), shiftEndTime: new TimeOnly(17, 0)));
        context.JobContactWindows.Add(JobContactWindow.Create(jobPosting.Id, windowStartTime: new TimeOnly(8, 0), windowEndTime: new TimeOnly(20, 0)));
        context.JobScreeningQuestions.Add(JobScreeningQuestion.Create(jobPosting.Id, "Do you have experience?"));
        context.CompensationPackages.Add(CompensationPackage.Create(jobPosting.Id, CurrencyCode.INR, PayFrequency.Monthly, grossMinAmount: 30000, grossMaxAmount: 50000));
        context.JobInterviewWindows.Add(JobInterviewWindow.Create(jobPosting.Id, InterviewType.Virtual, new DateOnly(2026, 10, 15)));
        context.JobLocations.Add(JobLocation.Create(jobPosting.Id, addressLine1: "123 Main St", isPrimary: true));
        context.JobBenefits.Add(JobBenefit.Create(jobPosting.Id, Guid.NewGuid()));

        await context.SaveChangesAsync();

        // Act - retrieve the aggregate
        var retrieved = await context.JobPostings
            .Include(j => j.JobPostingRole)
            .Include(j => j.JobSkillRequirements)
            .Include(j => j.JobLanguageRequirements)
            .Include(j => j.JobCredentialRequirements)
            .Include(j => j.JobAssetRequirements)
            .Include(j => j.JobExperienceRequirements)
            .Include(j => j.JobEducationRequirements)
            .Include(j => j.JobSchedules)
            .Include(j => j.JobContactWindows)
            .Include(j => j.JobBenefits)
            .Include(j => j.JobScreeningQuestions)
            .Include(j => j.JobInterviewWindows)
            .Include(j => j.JobScreeningQuestions)
            .Include(j => j.JobInterviewWindows)
            .Include(j => j.JobLocations)
            .Include(j => j.JobBenefits)
            .FirstOrDefaultAsync(j => j.Id == jobPosting.Id);

        // Assert
        Assert.NotNull(retrieved);
        Assert.Equal("Senior Engineer", retrieved.Title);
        Assert.Equal(DraftStatus.Draft, retrieved.Status);
        Assert.Equal(5, retrieved.VacancyCount);
        Assert.Equal(Urgency.High, retrieved.Urgency);
        Assert.Single(retrieved.JobSkillRequirements);
        Assert.Single(retrieved.JobLanguageRequirements);
        Assert.Single(retrieved.JobCredentialRequirements);
        Assert.Single(retrieved.JobAssetRequirements);
        Assert.Single(retrieved.JobExperienceRequirements);
        Assert.Single(retrieved.JobEducationRequirements);
        Assert.Single(retrieved.JobSchedules);
        Assert.Single(retrieved.JobContactWindows);
        Assert.Single(retrieved.JobScreeningQuestions);
        Assert.Equal(1, await context.CompensationPackages.CountAsync(x => x.JobPostingId == jobPosting.Id));
        Assert.Single(retrieved.JobInterviewWindows);
        Assert.Single(retrieved.JobLocations);
        Assert.Single(retrieved.JobBenefits);
    }

    [Fact]
    public async Task JobPosting_CollectionUpdates_PersistCorrectly()
    {
        await using var context = CreateContext();

        var jobPosting = JobPosting.Create(Guid.NewGuid(), "Title", "Desc", EngagementMode.FullTime);
        context.JobPostings.Add(jobPosting);
        await context.SaveChangesAsync();

        // Add multiple skill requirements
        context.JobSkillRequirements.Add(JobSkillRequirement.Create(jobPosting.Id, 1, RequirementLevel.Required, ApplicationGate.Block));
        context.JobSkillRequirements.Add(JobSkillRequirement.Create(jobPosting.Id, 2, RequirementLevel.Preferred, ApplicationGate.Warn));
        context.JobSkillRequirements.Add(JobSkillRequirement.Create(jobPosting.Id, 3, RequirementLevel.Optional, ApplicationGate.None));
        await context.SaveChangesAsync();

        // Act - retrieve and count
        var skills = await context.JobSkillRequirements.Where(s => s.JobPostingId == jobPosting.Id).ToListAsync();

        // Assert
        Assert.Equal(3, skills.Count);
        Assert.Contains(skills, s => s.SkillId == 1 && s.Level == RequirementLevel.Required);
        Assert.Contains(skills, s => s.SkillId == 2 && s.Level == RequirementLevel.Preferred);
        Assert.Contains(skills, s => s.SkillId == 3 && s.Level == RequirementLevel.Optional);
    }

    [Fact]
    public async Task JobPosting_RequirementLevelAndGate_CorrectlyStored()
    {
        await using var context = CreateContext();

        var jobPosting = JobPosting.Create(Guid.NewGuid(), "Title", "Desc", EngagementMode.FullTime);
        context.JobPostings.Add(jobPosting);
        await context.SaveChangesAsync();

        var req = JobSkillRequirement.Create(jobPosting.Id, 42, RequirementLevel.Required, ApplicationGate.Block);
        context.JobSkillRequirements.Add(req);
        await context.SaveChangesAsync();

        // Act
        var retrieved = await context.JobSkillRequirements.FirstOrDefaultAsync(s => s.Id == req.Id);

        // Assert
        Assert.NotNull(retrieved);
        Assert.Equal(RequirementLevel.Required, retrieved.Level);
        Assert.Equal(ApplicationGate.Block, retrieved.ApplicationGate);
    }

    [Fact]
    public async Task JobPosting_UpdateDetails_PersistsChanges()
    {
        await using var context = CreateContext();

        var jobPosting = JobPosting.Create(Guid.NewGuid(), "Original Title", "Original Desc", EngagementMode.FullTime);
        context.JobPostings.Add(jobPosting);
        await context.SaveChangesAsync();

        // Act
        jobPosting.UpdateDetails("Updated Title", "Updated Desc", EngagementMode.PartTime, 10, Urgency.High, DateTime.UtcNow.AddDays(60));
        await context.SaveChangesAsync();

        // Assert
        var updated = await context.JobPostings.FirstOrDefaultAsync(j => j.Id == jobPosting.Id);
        Assert.NotNull(updated);
        Assert.Equal("Updated Title", updated.Title);
        Assert.Equal("Updated Desc", updated.Description);
        Assert.Equal(EngagementMode.PartTime, updated.EngagementMode);
        Assert.Equal(10, updated.VacancyCount);
        Assert.Equal(Urgency.High, updated.Urgency);
        Assert.NotNull(updated.UpdatedAt);
    }

    [Fact]
    public async Task JobPosting_StateTransition_PersistsCorrectly()
    {
        await using var context = CreateContext();

        var jobPosting = JobPosting.Create(Guid.NewGuid(), "Title", "Desc", EngagementMode.FullTime);
        context.JobPostings.Add(jobPosting);
        await context.SaveChangesAsync();

        // Act - Submit then Publish
        jobPosting.Submit();
        await context.SaveChangesAsync();

        var submitted = await context.JobPostings.FirstOrDefaultAsync(j => j.Id == jobPosting.Id);
        Assert.Equal(DraftStatus.Submitted, submitted!.Status);

        jobPosting.Publish();
        await context.SaveChangesAsync();

        var published = await context.JobPostings.FirstOrDefaultAsync(j => j.Id == jobPosting.Id);
        Assert.Equal(DraftStatus.Published, published!.Status);
        Assert.NotNull(published.PostedAt);

        // Close
        jobPosting.Close();
        await context.SaveChangesAsync();

        var closed = await context.JobPostings.FirstOrDefaultAsync(j => j.Id == jobPosting.Id);
        Assert.Equal(DraftStatus.Closed, closed!.Status);
    }

    [Fact]
    public async Task JobPosting_CompensationPackage_CascadeDelete()
    {
        await using var context = CreateContext();

        var jobPosting = JobPosting.Create(Guid.NewGuid(), "Title", "Desc", EngagementMode.FullTime);
        context.JobPostings.Add(jobPosting);
        var compensation = CompensationPackage.Create(jobPosting.Id, CurrencyCode.INR, PayFrequency.Monthly, grossMinAmount: 30000, grossMaxAmount: 50000);
        context.CompensationPackages.Add(compensation);
        await context.SaveChangesAsync();

        // Act - Remove the job posting (cascade should delete compensation)
        context.JobPostings.Remove(jobPosting);
        await context.SaveChangesAsync();

        // Assert
        var compensationCount = await context.CompensationPackages.CountAsync(c => c.JobPostingId == jobPosting.Id);
        Assert.Equal(0, compensationCount);
    }

    [Fact]
    public async Task JobPosting_Requirements_CascadeDelete()
    {
        await using var context = CreateContext();

        var jobPosting = JobPosting.Create(Guid.NewGuid(), "Title", "Desc", EngagementMode.FullTime);
        context.JobPostings.Add(jobPosting);
        context.JobSkillRequirements.Add(JobSkillRequirement.Create(jobPosting.Id, 42, RequirementLevel.Required, ApplicationGate.Warn));
        context.JobLanguageRequirements.Add(JobLanguageRequirement.Create(jobPosting.Id, "en", RequirementLevel.Required, ApplicationGate.Warn));
        context.JobCredentialRequirements.Add(JobCredentialRequirement.Create(jobPosting.Id, 7, RequirementLevel.Preferred, ApplicationGate.Block));
        context.JobAssetRequirements.Add(JobAssetRequirement.Create(jobPosting.Id, 3, RequirementLevel.Optional, ApplicationGate.None));
        context.JobExperienceRequirements.Add(JobExperienceRequirement.Create(jobPosting.Id, "Experience", 2, 10));
        context.JobEducationRequirements.Add(JobEducationRequirement.Create(jobPosting.Id, "BS", "Computer Science"));
        await context.SaveChangesAsync();

        // Act - Remove the job posting
        context.JobPostings.Remove(jobPosting);
        await context.SaveChangesAsync();

        // Assert - all requirements should be cascade deleted
        Assert.Equal(0, await context.JobSkillRequirements.CountAsync(s => s.JobPostingId == jobPosting.Id));
        Assert.Equal(0, await context.JobLanguageRequirements.CountAsync(s => s.JobPostingId == jobPosting.Id));
        Assert.Equal(0, await context.JobCredentialRequirements.CountAsync(s => s.JobPostingId == jobPosting.Id));
        Assert.Equal(0, await context.JobAssetRequirements.CountAsync(s => s.JobPostingId == jobPosting.Id));
        Assert.Equal(0, await context.JobExperienceRequirements.CountAsync(s => s.JobPostingId == jobPosting.Id));
        Assert.Equal(0, await context.JobEducationRequirements.CountAsync(s => s.JobPostingId == jobPosting.Id));
    }

    [Fact]
    public async Task JobPosting_SchedulesAndContactWindows_CascadeDelete()
    {
        await using var context = CreateContext();

        var jobPosting = JobPosting.Create(Guid.NewGuid(), "Title", "Desc", EngagementMode.FullTime);
        context.JobPostings.Add(jobPosting);
        context.JobSchedules.Add(JobSchedule.Create(jobPosting.Id, shiftStartTime: new TimeOnly(9, 0), shiftEndTime: new TimeOnly(17, 0)));
        context.JobContactWindows.Add(JobContactWindow.Create(jobPosting.Id, windowStartTime: new TimeOnly(8, 0), windowEndTime: new TimeOnly(20, 0)));
        await context.SaveChangesAsync();

        // Act - Remove the job posting
        context.JobPostings.Remove(jobPosting);
        await context.SaveChangesAsync();

        // Assert
        Assert.Equal(0, await context.JobSchedules.CountAsync(s => s.JobPostingId == jobPosting.Id));
        Assert.Equal(0, await context.JobContactWindows.CountAsync(w => w.JobPostingId == jobPosting.Id));
    }

    [Fact]
    public async Task JobPosting_ScreeningQuestions_CascadeDelete()
    {
        await using var context = CreateContext();

        var jobPosting = JobPosting.Create(Guid.NewGuid(), "Title", "Desc", EngagementMode.FullTime);
        context.JobPostings.Add(jobPosting);
        context.JobScreeningQuestions.Add(JobScreeningQuestion.Create(jobPosting.Id, "Question 1"));
        context.JobScreeningQuestions.Add(JobScreeningQuestion.Create(jobPosting.Id, "Question 2"));
        await context.SaveChangesAsync();

        // Act - Remove the job posting
        context.JobPostings.Remove(jobPosting);
        await context.SaveChangesAsync();

        // Assert
        Assert.Equal(0, await context.JobScreeningQuestions.CountAsync(s => s.JobPostingId == jobPosting.Id));
    }

    [Fact]
    public async Task JobPosting_Locations_CascadeDelete()
    {
        await using var context = CreateContext();

        var jobPosting = JobPosting.Create(Guid.NewGuid(), "Title", "Desc", EngagementMode.FullTime);
        context.JobPostings.Add(jobPosting);
        context.JobLocations.Add(JobLocation.Create(jobPosting.Id, addressLine1: "123 Main St", isPrimary: true));
        context.JobLocations.Add(JobLocation.Create(jobPosting.Id, addressLine1: "456 Oak Ave", isPrimary: false));
        await context.SaveChangesAsync();

        // Act - Remove the job posting
        context.JobPostings.Remove(jobPosting);
        await context.SaveChangesAsync();

        // Assert
        Assert.Equal(0, await context.JobLocations.CountAsync(l => l.JobPostingId == jobPosting.Id));
    }

    [Fact]
    public async Task JobPosting_InterviewWindows_CascadeDelete()
    {
        await using var context = CreateContext();

        var jobPosting = JobPosting.Create(Guid.NewGuid(), "Title", "Desc", EngagementMode.FullTime);
        context.JobPostings.Add(jobPosting);
        context.JobInterviewWindows.Add(JobInterviewWindow.Create(jobPosting.Id, InterviewType.Virtual, new DateOnly(2026, 10, 15)));
        await context.SaveChangesAsync();

        // Act - Remove the job posting
        context.JobPostings.Remove(jobPosting);
        await context.SaveChangesAsync();

        // Assert
        Assert.Equal(0, await context.JobInterviewWindows.CountAsync(w => w.JobPostingId == jobPosting.Id));
    }

    [Fact]
    public async Task JobPosting_Benefits_CascadeDelete()
    {
        await using var context = CreateContext();

        var jobPosting = JobPosting.Create(Guid.NewGuid(), "Title", "Desc", EngagementMode.FullTime);
        context.JobPostings.Add(jobPosting);
        context.JobBenefits.Add(JobBenefit.Create(jobPosting.Id, Guid.NewGuid()));
        context.JobBenefits.Add(JobBenefit.Create(jobPosting.Id, Guid.NewGuid()));
        await context.SaveChangesAsync();

        // Act - Remove the job posting
        context.JobPostings.Remove(jobPosting);
        await context.SaveChangesAsync();

        // Assert
        Assert.Equal(0, await context.JobBenefits.CountAsync(b => b.JobPostingId == jobPosting.Id));
    }
}
