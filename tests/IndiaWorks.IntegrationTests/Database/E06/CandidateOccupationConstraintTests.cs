using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E06;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E06;

/// <summary>
/// Applies the full migration chain, including IW8-116_CandidateOccupation, to an
/// empty SQL Server database and then exercises the story's product constraints
/// against the real database engine.
/// </summary>
[Collection(E06DatabaseCollection.Name)]
public sealed class CandidateOccupationConstraintTests
{
    private readonly E06DatabaseFixture _fixture;

    public CandidateOccupationConstraintTests(E06DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    private async Task<AppDbContext> CreateMigratedContextAsync()
    {
        return await _fixture.GetCleanContextAsync();
    }

    private static async Task<(CandidateProfile Profile, Role Role, Specialisation Specialisation)> SeedAsync(AppDbContext context)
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

        var account = UserAccount.Create($"candidate-{Guid.NewGuid():N}");
        context.UserAccounts.Add(account);
        await context.SaveChangesAsync();

        var profile = CandidateProfile.Create(account.Id);
        context.CandidateProfiles.Add(profile);
        await context.SaveChangesAsync();

        return (profile, role, specialisation);
    }

    [Fact]
    public async Task CleanSqlServer_MigrationApplies_And_MultipleOccupationsPersist()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, role, specialisation) = await SeedAsync(context);

            context.CandidateOccupations.Add(CandidateOccupation.Create(
                profile.Id, role.Id, experienceMonths: 48, isPrimary: true, isCurrent: true));
            context.CandidateOccupations.Add(CandidateOccupation.Create(
                profile.Id, role.Id, specialisationId: specialisation.Id, experienceMonths: 12, isCurrent: false));
            await context.SaveChangesAsync();

            var stored = await context.CandidateOccupations
                .AsNoTracking()
                .Where(o => o.CandidateProfileId == profile.Id)
                .OrderByDescending(o => o.ExperienceMonths)
                .ToListAsync();

            Assert.Equal(2, stored.Count);
            Assert.Equal(48, stored[0].ExperienceMonths);
            Assert.True(stored[0].IsPrimary);
            Assert.True(stored[0].IsCurrent);
            Assert.Equal(VerificationStatus.Unverified, stored[0].VerificationStatus);
            Assert.Equal(specialisation.Id, stored[1].SpecialisationId);
            Assert.False(stored[1].IsPrimary);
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
            var (profile, role, specialisation) = await SeedAsync(context);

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
    public async Task CleanSqlServer_RejectsDuplicateRoleOccupationWithoutSpecialisation()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, role, _) = await SeedAsync(context);

            context.CandidateOccupations.Add(CandidateOccupation.Create(profile.Id, role.Id, experienceMonths: 6));
            await context.SaveChangesAsync();

            context.CandidateOccupations.Add(CandidateOccupation.Create(profile.Id, role.Id, experienceMonths: 9));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsDuplicateRoleSpecialisationPair()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, role, specialisation) = await SeedAsync(context);

            context.CandidateOccupations.Add(CandidateOccupation.Create(profile.Id, role.Id, specialisation.Id));
            await context.SaveChangesAsync();

            context.CandidateOccupations.Add(CandidateOccupation.Create(profile.Id, role.Id, specialisation.Id));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsOccupationForUnknownTaxonomyRole()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, _, _) = await SeedAsync(context);

            context.CandidateOccupations.Add(CandidateOccupation.Create(profile.Id, roleId: 999_999));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsOccupationForUnknownCandidateProfile()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (_, role, _) = await SeedAsync(context);

            context.CandidateOccupations.Add(CandidateOccupation.Create(Guid.NewGuid(), role.Id));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_CascadeDeletesOccupationsWhenCandidateProfileIsDeleted()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, role, specialisation) = await SeedAsync(context);

            context.CandidateOccupations.Add(CandidateOccupation.Create(profile.Id, role.Id, isPrimary: true));
            context.CandidateOccupations.Add(CandidateOccupation.Create(profile.Id, role.Id, specialisation.Id));
            await context.SaveChangesAsync();

            context.CandidateProfiles.Remove(profile);
            await context.SaveChangesAsync();

            Assert.Equal(0, await context.CandidateOccupations.CountAsync(o => o.CandidateProfileId == profile.Id));
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_KeepsTaxonomyRoleWhenOccupationIsDeleted()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, role, _) = await SeedAsync(context);

            var occupation = CandidateOccupation.Create(profile.Id, role.Id);
            context.CandidateOccupations.Add(occupation);
            await context.SaveChangesAsync();

            context.CandidateOccupations.Remove(occupation);
            await context.SaveChangesAsync();

            var roleStillExists = await context.Roles.AsNoTracking().AnyAsync(r => r.Id == role.Id);
            Assert.True(roleStillExists);
        }
        finally
        {
            await Task.CompletedTask;
        }
    }
}
