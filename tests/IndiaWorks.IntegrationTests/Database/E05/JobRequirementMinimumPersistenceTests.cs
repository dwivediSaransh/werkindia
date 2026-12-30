using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E05;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace IndiaWorks.IntegrationTests.Database.E05;

public sealed class JobRequirementMinimumPersistenceTests(SqlServerContainerFixture fixture)
    : IClassFixture<SqlServerContainerFixture>
{
    [Fact]
    public async Task UpgradePreservesLegacyRequirementsAndRoundTripsNewMinimums()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(fixture.ConnectionString).Options;
        var organisation = Organisation.Create("Requirement migration test organisation");
        var job = JobPosting.Create(organisation.Id, "Driver", "Local work", EngagementMode.FullTime);
        var version = TaxonomyVersion.Create("99.0.83", DateTime.UtcNow, TaxonomyVersionStatus.Active);
        var languageId = Guid.NewGuid();
        var skillRequirementId = Guid.NewGuid();

        await using (var previous = new AppDbContext(options))
        {
            await previous.GetService<IMigrator>().MigrateAsync("20261123045521_IW8_248_DurableAdminAudit");
            previous.AddRange(organisation, job, version);
            await previous.SaveChangesAsync();
            var skill = Skill.Create("REQUIREMENT-TEST", "Requirement test skill", version.Id);
            previous.Skills.Add(skill);
            await previous.SaveChangesAsync();

            await previous.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO dbo.JobLanguageRequirements (Id, JobPostingId, LanguageCode, Level, ApplicationGate)
                VALUES ({languageId}, {job.Id}, {"MR"}, {"Preferred"}, {"Warn"});
                INSERT INTO dbo.JobSkillRequirements (Id, JobPostingId, SkillId, Level, ApplicationGate)
                VALUES ({skillRequirementId}, {job.Id}, {skill.Id}, {"Preferred"}, {"Warn"});
                """);
        }

        await using (var upgraded = new AppDbContext(options))
        {
            await upgraded.Database.MigrateAsync();
            await upgraded.Database.MigrateAsync();
            var language = await upgraded.JobLanguageRequirements.SingleAsync(row => row.Id == languageId);
            var skill = await upgraded.JobSkillRequirements.SingleAsync(row => row.Id == skillRequirementId);
            Assert.Null(language.MinProficiency);
            Assert.Null(skill.MinProficiency);
            Assert.Null(skill.MinMonthsExperience);
            Assert.Equal(ApplicationGate.Warn, language.ApplicationGate);
            Assert.Equal(ApplicationGate.Warn, skill.ApplicationGate);
            language.SetMinimumProficiency(" fluent ");
            skill.SetMinimums(" intermediate ", 12);
            await upgraded.SaveChangesAsync();
        }

        await using var verification = new AppDbContext(options);
        var savedLanguage = await verification.JobLanguageRequirements.AsNoTracking().SingleAsync(row => row.Id == languageId);
        var savedSkill = await verification.JobSkillRequirements.AsNoTracking().SingleAsync(row => row.Id == skillRequirementId);
        Assert.Equal("FLUENT", savedLanguage.MinProficiency);
        Assert.Equal("INTERMEDIATE", savedSkill.MinProficiency);
        Assert.Equal(12, savedSkill.MinMonthsExperience);
    }
}
