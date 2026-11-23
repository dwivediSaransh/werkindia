using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E06;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E06;

/// <summary>
/// Applies the full migration chain, including IW8-120_CandidateConsentDiscoverability, to an
/// empty SQL Server database and then exercises the story's product constraints and persistence
/// behaviour against the real database engine.
/// </summary>
[Collection(E06DatabaseCollection.Name)]
public sealed class CandidateConsentConstraintTests
{
    private static readonly DateTime GrantedAt = new(2026, 10, 1, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime LaterAt = new(2026, 10, 2, 9, 0, 0, DateTimeKind.Utc);

    private readonly E06DatabaseFixture _fixture;

    public CandidateConsentConstraintTests(E06DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    private async Task<AppDbContext> CreateMigratedContextAsync()
    {
        return await _fixture.GetCleanContextAsync();
    }

    private static async Task<CandidateProfile> SeedProfileAsync(AppDbContext context)
    {
        // IW8-121 enforces the CandidateProfile -> UserAccount foreign key, so the owning
        // user account must exist before the profile is persisted.
        var account = UserAccount.Create($"candidate-{Guid.NewGuid():N}");
        context.UserAccounts.Add(account);
        await context.SaveChangesAsync();

        var profile = CandidateProfile.Create(account.Id);
        context.CandidateProfiles.Add(profile);
        await context.SaveChangesAsync();
        return profile;
    }

    [Fact]
    public async Task CleanSqlServer_MigrationApplies_And_ConsentAndDiscoverabilityPersistRoundTrip()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var profile = await SeedProfileAsync(context);

            // Default discoverability is APPLIED_JOBS_ONLY until the candidate opts in.
            var reloadedProfile = await context.CandidateProfiles
                .AsNoTracking()
                .SingleAsync(p => p.Id == profile.Id);
            Assert.Equal(CandidateDiscoverability.AppliedJobsOnly, reloadedProfile.DiscoverabilityStatus);

            profile.SetDiscoverability(CandidateDiscoverability.SearchableVerifiedEmployers);

            var granted = CandidateConsent.Create(
                profile.Id,
                CandidateConsentPurpose.TalentPoolDiscovery,
                "2026-10",
                source: "ProfileWizard",
                expiresAt: GrantedAt.AddDays(180));
            granted.Grant(GrantedAt);

            var withdrawn = CandidateConsent.Create(
                profile.Id, CandidateConsentPurpose.EmployerContact, "2026-10");
            withdrawn.Grant(GrantedAt);
            withdrawn.Withdraw(LaterAt);

            context.CandidateConsents.AddRange(granted, withdrawn);
            await context.SaveChangesAsync();

            var persistedGrant = await context.CandidateConsents
                .AsNoTracking()
                .SingleAsync(c => c.CandidateProfileId == profile.Id
                                  && c.Purpose == CandidateConsentPurpose.TalentPoolDiscovery);
            Assert.Equal(CandidateConsentStatus.Granted, persistedGrant.Status);
            Assert.Equal("2026-10", persistedGrant.NoticeVersion);
            Assert.Equal(GrantedAt, persistedGrant.GrantedAt);
            Assert.Null(persistedGrant.WithdrawnAt);
            Assert.Equal(GrantedAt.AddDays(180), persistedGrant.ExpiresAt);
            Assert.Equal("ProfileWizard", persistedGrant.Source);
            Assert.True(persistedGrant.IsGrantedFor("2026-10", LaterAt));

            var persistedWithdrawal = await context.CandidateConsents
                .AsNoTracking()
                .SingleAsync(c => c.CandidateProfileId == profile.Id
                                  && c.Purpose == CandidateConsentPurpose.EmployerContact);
            Assert.Equal(CandidateConsentStatus.Withdrawn, persistedWithdrawal.Status);
            Assert.Equal(GrantedAt, persistedWithdrawal.GrantedAt);
            Assert.Equal(LaterAt, persistedWithdrawal.WithdrawnAt);
            Assert.False(persistedWithdrawal.IsGrantedFor("2026-10", LaterAt));

            var persistedProfile = await context.CandidateProfiles
                .AsNoTracking()
                .SingleAsync(p => p.Id == profile.Id);
            Assert.Equal(CandidateDiscoverability.SearchableVerifiedEmployers, persistedProfile.DiscoverabilityStatus);
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsDuplicateConsentForSamePurposeAndNoticeVersion()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var profile = await SeedProfileAsync(context);

            context.CandidateConsents.Add(CandidateConsent.Create(
                profile.Id, CandidateConsentPurpose.TalentPoolDiscovery, "2026-10"));
            await context.SaveChangesAsync();

            context.CandidateConsents.Add(CandidateConsent.Create(
                profile.Id, CandidateConsentPurpose.TalentPoolDiscovery, "2026-10"));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_AllowsSamePurposeForDifferentNoticeVersion()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var profile = await SeedProfileAsync(context);

            context.CandidateConsents.Add(CandidateConsent.Create(
                profile.Id, CandidateConsentPurpose.TalentPoolDiscovery, "2026-10"));
            context.CandidateConsents.Add(CandidateConsent.Create(
                profile.Id, CandidateConsentPurpose.TalentPoolDiscovery, "2027-01"));
            await context.SaveChangesAsync();

            var versions = await context.CandidateConsents
                .AsNoTracking()
                .Where(c => c.CandidateProfileId == profile.Id)
                .Select(c => c.NoticeVersion)
                .OrderBy(v => v)
                .ToListAsync();

            Assert.Equal(new[] { "2026-10", "2027-01" }, versions);
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsConsentForUnknownCandidateProfile()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            context.CandidateConsents.Add(CandidateConsent.Create(
                Guid.NewGuid(), CandidateConsentPurpose.EmployerContact, "2026-10"));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsGrantedConsentWithoutGrantTimestampBelowDomainGuard()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var profile = await SeedProfileAsync(context);

            // Bypass the domain guard to prove the database check constraint also fails closed.
            await Assert.ThrowsAnyAsync<Exception>(async () =>
                await context.Database.ExecuteSqlRawAsync(
                    "INSERT INTO [CandidateConsents] " +
                    "([Id],[CandidateProfileId],[Purpose],[NoticeVersion],[Status],[CreatedAt]) " +
                    "VALUES ({0},{1},'EmployerContact','2026-10','Granted',SYSUTCDATETIME())",
                    Guid.NewGuid(),
                    profile.Id));
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsWithdrawnConsentWithoutWithdrawnTimestampBelowDomainGuard()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var profile = await SeedProfileAsync(context);

            await Assert.ThrowsAnyAsync<Exception>(async () =>
                await context.Database.ExecuteSqlRawAsync(
                    "INSERT INTO [CandidateConsents] " +
                    "([Id],[CandidateProfileId],[Purpose],[NoticeVersion],[Status],[GrantedAt],[CreatedAt]) " +
                    "VALUES ({0},{1},'EmployerContact','2026-10','Withdrawn',SYSUTCDATETIME(),SYSUTCDATETIME())",
                    Guid.NewGuid(),
                    profile.Id));
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsExpiryNotAfterGrantBelowDomainGuard()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var profile = await SeedProfileAsync(context);

            await Assert.ThrowsAnyAsync<Exception>(async () =>
                await context.Database.ExecuteSqlRawAsync(
                    "INSERT INTO [CandidateConsents] " +
                    "([Id],[CandidateProfileId],[Purpose],[NoticeVersion],[Status],[GrantedAt],[ExpiresAt],[CreatedAt]) " +
                    "VALUES ({0},{1},'EmployerContact','2026-10','Granted'," +
                    "DATEADD(DAY, 1, SYSUTCDATETIME()), SYSUTCDATETIME(), SYSUTCDATETIME())",
                    Guid.NewGuid(),
                    profile.Id));
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsUnknownDiscoverabilityValueBelowDomainGuard()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var profile = await SeedProfileAsync(context);

            await Assert.ThrowsAnyAsync<Exception>(async () =>
                await context.Database.ExecuteSqlRawAsync(
                    "UPDATE [CandidateProfiles] SET [DiscoverabilityStatus] = 'EVERYONE' WHERE [Id] = {0}",
                    profile.Id));
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_CascadeDeletesConsentWhenCandidateProfileIsDeleted()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var profile = await SeedProfileAsync(context);

            var consent = CandidateConsent.Create(
                profile.Id, CandidateConsentPurpose.JobApplicationProcessing, "2026-10");
            consent.Grant(GrantedAt);
            context.CandidateConsents.Add(consent);
            await context.SaveChangesAsync();

            context.CandidateProfiles.Remove(profile);
            await context.SaveChangesAsync();

            Assert.Equal(0, await context.CandidateConsents.CountAsync(c => c.CandidateProfileId == profile.Id));
        }
        finally
        {
            await Task.CompletedTask;
        }
    }
}
