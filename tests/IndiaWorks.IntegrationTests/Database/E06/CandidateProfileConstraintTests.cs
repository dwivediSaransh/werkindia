using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E06;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E06;

/// <summary>
/// IW8-121: applies the full migration chain, including
/// IW8-121_CandidateProfileUserAccountForeignKey, to an empty SQL Server database and then
/// exercises the candidate-profile relationship and index invariants against the real engine.
///
/// The story objective is "correct nullable relationships, unique primary occupation rule and
/// privacy indexes". The migration itself is one foreign key, so this class proves both halves:
/// the relationship is enforced by SQL Server, and the product indexes that make the candidate
/// profile slice correct (single primary occupation, discoverability privacy index) behave as
/// designed on real data.
/// </summary>
[Collection(E06DatabaseCollection.Name)]
public sealed class CandidateProfileConstraintTests
{
    private readonly E06DatabaseFixture _fixture;

    public CandidateProfileConstraintTests(E06DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    private async Task<AppDbContext> CreateMigratedContextAsync()
    {
        return await _fixture.GetCleanContextAsync();
    }

    private static async Task<UserAccount> SeedUserAccountAsync(AppDbContext context)
    {
        var account = UserAccount.Create($"candidate-{Guid.NewGuid():N}");
        context.UserAccounts.Add(account);
        await context.SaveChangesAsync();
        return account;
    }

    private static async Task<(CandidateProfile Profile, Role Role, Specialisation Specialisation)>
        SeedProfileAndTaxonomyAsync(AppDbContext context)
    {
        var version = TaxonomyVersion.Create("1.0.0", DateTime.UtcNow, TaxonomyVersionStatus.Active);
        context.TaxonomyVersions.Add(version);
        await context.SaveChangesAsync();

        var family = JobFamily.Create("DELIVERY", "Delivery", version.Id);
        context.JobFamilies.Add(family);
        await context.SaveChangesAsync();

        var role = Role.Create("Courier Driver", "courier-driver", family.Id, version.Id);
        context.Roles.Add(role);
        await context.SaveChangesAsync();

        var specialisation = Specialisation.Create(role.Id, "Two Wheeler", "TW");
        context.Specialisations.Add(specialisation);

        var account = await SeedUserAccountAsync(context);
        var profile = CandidateProfile.Create(account.Id, "Test Candidate");
        context.CandidateProfiles.Add(profile);
        await context.SaveChangesAsync();

        return (profile, role, specialisation);
    }

    [Fact]
    public async Task CleanSqlServer_MigrationApplies_And_ProfilePersistsWithItsOwningUserAccount()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var account = await SeedUserAccountAsync(context);

            var profile = CandidateProfile.Create(account.Id, "Test Candidate");
            context.CandidateProfiles.Add(profile);
            await context.SaveChangesAsync();

            var stored = await context.CandidateProfiles
                .AsNoTracking()
                .SingleAsync(p => p.UserAccountId == account.Id);

            Assert.Equal(profile.Id, stored.Id);
            Assert.Equal(account.Id, stored.UserAccountId);
            Assert.Equal("Test Candidate", stored.DisplayName);
            Assert.Equal(CandidateProfileStatus.Active, stored.ProfileStatus);
            Assert.Equal(CandidateVisibilityStatus.Limited, stored.VisibilityStatus);

            // Discoverability defaults to APPLIED_JOBS_ONLY: never discoverable until opt-in.
            Assert.Equal(CandidateDiscoverability.AppliedJobsOnly, stored.DiscoverabilityStatus);

            // The relationship is a real FK, so the owning account resolves through the database.
            var owningAccount = await context.UserAccounts
                .AsNoTracking()
                .SingleAsync(a => a.Id == stored.UserAccountId);
            Assert.Equal(account.DisplayName, owningAccount.DisplayName);
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsCandidateProfileForUnknownUserAccount()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            // No UserAccounts row is seeded: this is the orphan-profile case the new foreign key
            // exists to reject. Before IW8-121 this insert succeeded against the real database.
            context.CandidateProfiles.Add(CandidateProfile.Create(Guid.NewGuid()));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsSecondPrimaryOccupationForSameCandidate()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, role, specialisation) = await SeedProfileAndTaxonomyAsync(context);

            context.CandidateOccupations.Add(CandidateOccupation.Create(profile.Id, role.Id, isPrimary: true));
            await context.SaveChangesAsync();

            context.CandidateOccupations.Add(CandidateOccupation.Create(
                profile.Id, role.Id, specialisationId: specialisation.Id, isPrimary: true));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsSecondProfileForSameUserAccount()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var account = await SeedUserAccountAsync(context);

            context.CandidateProfiles.Add(CandidateProfile.Create(account.Id));
            await context.SaveChangesAsync();

            context.CandidateProfiles.Add(CandidateProfile.Create(account.Id));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_DeletingUserAccountIsRestrictedWhileCandidateProfileExists()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var account = await SeedUserAccountAsync(context);

            context.CandidateProfiles.Add(CandidateProfile.Create(account.Id));
            await context.SaveChangesAsync();

            // Delete the account row directly in the engine so the database's own foreign key is
            // what rejects it (not EF change-tracker fixup). Restrict is the approved intent: the
            // engine default has no ON DELETE clause, and a cascade here would silently remove the
            // candidate profile together with its occupations, education, skills, credentials,
            // preferences and consent history.
            var deleteAccount = async () =>
                await context.Database.ExecuteSqlRawAsync("DELETE FROM UserAccounts WHERE Id = {0}", account.Id);

            var error = await Assert.ThrowsAnyAsync<SqlException>(deleteAccount);
            Assert.Equal(547, error.Number); // FK constraint conflict

            Assert.True(await context.CandidateProfiles
                .AsNoTracking()
                .AnyAsync(p => p.UserAccountId == account.Id));
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_PrivacyIndexedDiscoverabilityFiltersCandidateSearchProjection()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var optedInAccount = await SeedUserAccountAsync(context);
            var optedOutAccount = await SeedUserAccountAsync(context);

            var optedIn = CandidateProfile.Create(optedInAccount.Id, "Opted In");
            optedIn.SetDiscoverability(CandidateDiscoverability.SearchableVerifiedEmployers);

            var optedOut = CandidateProfile.Create(optedOutAccount.Id, "Opted Out");

            context.CandidateProfiles.AddRange(optedIn, optedOut);
            await context.SaveChangesAsync();

            // Candidate search projections must be able to prefilter on the privacy column before
            // any commercial/entitlement check runs.
            var searchable = await context.CandidateProfiles
                .AsNoTracking()
                .Where(p => p.DiscoverabilityStatus == CandidateDiscoverability.SearchableVerifiedEmployers)
                .Select(p => p.Id)
                .ToListAsync();

            Assert.Equal(new[] { optedIn.Id }, searchable);
            Assert.False(optedOut.IsSearchableByVerifiedEmployers());
            Assert.True(optedIn.IsSearchableByVerifiedEmployers());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }
}
