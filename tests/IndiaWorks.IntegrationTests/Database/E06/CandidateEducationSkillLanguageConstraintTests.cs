using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E06;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E06;

/// <summary>
/// Applies the full migration chain, including IW8-117_CandidateEducationSkillLanguage,
/// to an empty SQL Server database and then exercises the story's product
/// constraints against the real database engine.
/// </summary>
[Collection(E06DatabaseCollection.Name)]
public sealed class CandidateEducationSkillLanguageConstraintTests
{
    private readonly E06DatabaseFixture _fixture;

    public CandidateEducationSkillLanguageConstraintTests(E06DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    private async Task<AppDbContext> CreateMigratedContextAsync()
    {
        return await _fixture.GetCleanContextAsync();
    }

    private static async Task<(CandidateProfile Profile, Skill Skill)> SeedAsync(AppDbContext context)
    {
        var version = TaxonomyVersion.Create("1.0.0", DateTime.UtcNow, TaxonomyVersionStatus.Active);
        context.TaxonomyVersions.Add(version);
        await context.SaveChangesAsync();

        var skill = Skill.Create("WELDING", "Welding", version.Id);
        context.Skills.Add(skill);

        var account = UserAccount.Create($"candidate-{Guid.NewGuid():N}");
        context.UserAccounts.Add(account);
        await context.SaveChangesAsync();

        var profile = CandidateProfile.Create(account.Id);
        context.CandidateProfiles.Add(profile);
        await context.SaveChangesAsync();

        return (profile, skill);
    }

    [Fact]
    public async Task CleanSqlServer_MigrationApplies_And_StructuredRecordsPersist()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, skill) = await SeedAsync(context);

            context.CandidateEducations.Add(CandidateEducation.Create(
                profile.Id, "BACHELOR", "BSC-NURSING", "Nursing", "Government Medical College",
                completionYear: 2018, isHighest: true, verificationStatus: VerificationStatus.Verified));
            context.CandidateSkills.Add(CandidateSkill.Create(
                profile.Id, skill.Id, "ADVANCED", experienceMonths: 36, lastUsedDate: new DateOnly(2025, 6, 30)));
            context.CandidateLanguages.Add(CandidateLanguage.Create(
                profile.Id, "ENGLISH", "FLUENT", "PROFESSIONAL", "LIMITED"));
            await context.SaveChangesAsync();

            var education = await context.CandidateEducations.AsNoTracking().SingleAsync(e => e.CandidateProfileId == profile.Id);
            Assert.Equal("BACHELOR", education.EducationLevelCode);
            Assert.Equal("BSC-NURSING", education.CourseCode);
            Assert.Equal(2018, education.CompletionYear);
            Assert.True(education.IsHighest);
            Assert.Equal(VerificationStatus.Verified, education.VerificationStatus);

            var candidateSkill = await context.CandidateSkills.AsNoTracking().SingleAsync(s => s.CandidateProfileId == profile.Id);
            Assert.Equal(skill.Id, candidateSkill.SkillId);
            Assert.Equal("ADVANCED", candidateSkill.Proficiency);
            Assert.Equal(36, candidateSkill.ExperienceMonths);
            Assert.Equal(new DateOnly(2025, 6, 30), candidateSkill.LastUsedDate);
            Assert.Equal(VerificationStatus.Unverified, candidateSkill.VerificationStatus);

            var language = await context.CandidateLanguages.AsNoTracking().SingleAsync(l => l.CandidateProfileId == profile.Id);
            Assert.Equal("ENGLISH", language.LanguageCode);
            Assert.Equal("FLUENT", language.SpeakingLevel);
            Assert.Equal("PROFESSIONAL", language.ReadingLevel);
            Assert.Equal("LIMITED", language.WritingLevel);
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsSecondHighestEducationForSameCandidate()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, _) = await SeedAsync(context);

            context.CandidateEducations.Add(CandidateEducation.Create(profile.Id, "BACHELOR", isHighest: true));
            await context.SaveChangesAsync();

            context.CandidateEducations.Add(CandidateEducation.Create(profile.Id, "MASTER", isHighest: true));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsDuplicateSkillForSameCandidate()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, skill) = await SeedAsync(context);

            context.CandidateSkills.Add(CandidateSkill.Create(profile.Id, skill.Id, "BEGINNER"));
            await context.SaveChangesAsync();

            context.CandidateSkills.Add(CandidateSkill.Create(profile.Id, skill.Id, "ADVANCED"));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsDuplicateLanguageForSameCandidate()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, _) = await SeedAsync(context);

            context.CandidateLanguages.Add(CandidateLanguage.Create(profile.Id, "HINDI", "NATIVE"));
            await context.SaveChangesAsync();

            context.CandidateLanguages.Add(CandidateLanguage.Create(profile.Id, "HINDI", "FLUENT"));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsSkillForUnknownTaxonomySkill()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, _) = await SeedAsync(context);

            context.CandidateSkills.Add(CandidateSkill.Create(profile.Id, skillId: 999_999));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsRecordsForUnknownCandidateProfile()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (_, skill) = await SeedAsync(context);
            var unknownProfileId = Guid.NewGuid();

            context.CandidateEducations.Add(CandidateEducation.Create(unknownProfileId, "BACHELOR"));
            context.CandidateSkills.Add(CandidateSkill.Create(unknownProfileId, skill.Id));
            context.CandidateLanguages.Add(CandidateLanguage.Create(unknownProfileId, "HINDI"));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_CascadeDeletesStoryRecordsWhenCandidateProfileIsDeleted()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, skill) = await SeedAsync(context);

            context.CandidateEducations.Add(CandidateEducation.Create(profile.Id, "BACHELOR", isHighest: true));
            context.CandidateSkills.Add(CandidateSkill.Create(profile.Id, skill.Id, "ADVANCED"));
            context.CandidateLanguages.Add(CandidateLanguage.Create(profile.Id, "HINDI", "NATIVE"));
            await context.SaveChangesAsync();

            context.CandidateProfiles.Remove(profile);
            await context.SaveChangesAsync();

            Assert.Equal(0, await context.CandidateEducations.CountAsync(e => e.CandidateProfileId == profile.Id));
            Assert.Equal(0, await context.CandidateSkills.CountAsync(s => s.CandidateProfileId == profile.Id));
            Assert.Equal(0, await context.CandidateLanguages.CountAsync(l => l.CandidateProfileId == profile.Id));
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_KeepsTaxonomySkillWhenCandidateSkillIsDeleted()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, skill) = await SeedAsync(context);

            var candidateSkill = CandidateSkill.Create(profile.Id, skill.Id, "ADVANCED");
            context.CandidateSkills.Add(candidateSkill);
            await context.SaveChangesAsync();

            context.CandidateSkills.Remove(candidateSkill);
            await context.SaveChangesAsync();

            var skillStillExists = await context.Skills.AsNoTracking().AnyAsync(s => s.Id == skill.Id);
            Assert.True(skillStillExists);
        }
        finally
        {
            await Task.CompletedTask;
        }
    }
}
