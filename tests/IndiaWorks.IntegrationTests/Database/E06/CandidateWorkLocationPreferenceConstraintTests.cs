using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E06;

/// <summary>
/// Applies the full migration chain, including IW8-119_CandidateWorkLocationPreference,
/// to an empty SQL Server database and then exercises the story's product constraints
/// against the real database engine.
/// </summary>
[Collection(E06DatabaseCollection.Name)]
public sealed class CandidateWorkLocationPreferenceConstraintTests
{
    private readonly E06DatabaseFixture _fixture;

    public CandidateWorkLocationPreferenceConstraintTests(E06DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    private async Task<AppDbContext> CreateMigratedContextAsync()
    {
        return await _fixture.GetCleanContextAsync();
    }

    private static async Task<(CandidateProfile Profile, Geography City, Geography Locality)> SeedAsync(AppDbContext context)
    {
        var india = Geography.Create(GeographyType.Country, "India", "IN");
        var karnataka = Geography.Create(GeographyType.State, "Karnataka", "KA", india.Id);
        var city = Geography.Create(GeographyType.City, "Bengaluru", "BLR", karnataka.Id);
        var locality = Geography.Create(GeographyType.Locality, "Whitefield", "WFD", city.Id);
        context.Geographies.AddRange(india, karnataka, city, locality);

        var account = UserAccount.Create($"candidate-{Guid.NewGuid():N}");
        context.UserAccounts.Add(account);
        await context.SaveChangesAsync();

        var profile = CandidateProfile.Create(account.Id);
        context.CandidateProfiles.Add(profile);
        await context.SaveChangesAsync();

        return (profile, city, locality);
    }

    [Fact]
    public async Task CleanSqlServer_MigrationApplies_And_PreferencesPersistRoundTrip()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, city, locality) = await SeedAsync(context);

            context.CandidateWorkPreferences.Add(CandidateWorkPreference.Create(
                profile.Id,
                preferredEngagementModes: [EngagementMode.FullTime, EngagementMode.Contract],
                preferredWorkModes: [WorkMode.Hybrid, WorkMode.Remote],
                preferredShiftTypeCodes: ["DAY", "NIGHT"],
                expectedMonthlyMin: 30000m,
                expectedMonthlyMax: 55000m,
                noticePeriodDays: 30,
                availableFrom: new DateOnly(2026, 11, 15),
                willingToRelocate: true));

            context.CandidateLocationPreferences.Add(CandidateLocationPreference.Create(
                profile.Id, city.Id, radiusKm: 35.5m, priority: 1, isCurrentLocation: true, willingToRelocateHere: false));
            context.CandidateLocationPreferences.Add(CandidateLocationPreference.Create(
                profile.Id, locality.Id, radiusKm: 5m, priority: 2, willingToRelocateHere: true));

            await context.SaveChangesAsync();

            var workPreference = await context.CandidateWorkPreferences
                .AsNoTracking()
                .SingleAsync(p => p.CandidateProfileId == profile.Id);

            Assert.Equal([EngagementMode.FullTime, EngagementMode.Contract], workPreference.PreferredEngagementModes);
            Assert.Equal([WorkMode.Hybrid, WorkMode.Remote], workPreference.PreferredWorkModes);
            Assert.Equal(["DAY", "NIGHT"], workPreference.PreferredShiftTypeCodes);
            Assert.Equal(30000m, workPreference.ExpectedMonthlyMin);
            Assert.Equal(55000m, workPreference.ExpectedMonthlyMax);
            Assert.Equal(30, workPreference.NoticePeriodDays);
            Assert.Equal(new DateOnly(2026, 11, 15), workPreference.AvailableFrom);
            Assert.True(workPreference.WillingToRelocate);

            var locations = await context.CandidateLocationPreferences
                .AsNoTracking()
                .Where(p => p.CandidateProfileId == profile.Id)
                .OrderBy(p => p.Priority)
                .ToListAsync();

            Assert.Equal(2, locations.Count);
            Assert.Equal(city.Id, locations[0].GeographyId);
            Assert.Equal(35.5m, locations[0].RadiusKm);
            Assert.True(locations[0].IsCurrentLocation);
            Assert.False(locations[0].WillingToRelocateHere);
            Assert.Equal(locality.Id, locations[1].GeographyId);
            Assert.Equal(2, locations[1].Priority);
            Assert.True(locations[1].WillingToRelocateHere);
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsSecondWorkPreferenceForSameCandidate()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, _, _) = await SeedAsync(context);

            context.CandidateWorkPreferences.Add(CandidateWorkPreference.Create(
                profile.Id, preferredEngagementModes: [EngagementMode.FullTime]));
            await context.SaveChangesAsync();

            context.CandidateWorkPreferences.Add(CandidateWorkPreference.Create(
                profile.Id, preferredEngagementModes: [EngagementMode.PartTime]));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsDuplicateLocationPreferenceForSameGeography()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, city, _) = await SeedAsync(context);

            context.CandidateLocationPreferences.Add(CandidateLocationPreference.Create(profile.Id, city.Id));
            await context.SaveChangesAsync();

            context.CandidateLocationPreferences.Add(CandidateLocationPreference.Create(profile.Id, city.Id, priority: 2));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsSecondCurrentLocationForSameCandidate()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, city, locality) = await SeedAsync(context);

            context.CandidateLocationPreferences.Add(CandidateLocationPreference.Create(
                profile.Id, city.Id, isCurrentLocation: true));
            await context.SaveChangesAsync();

            context.CandidateLocationPreferences.Add(CandidateLocationPreference.Create(
                profile.Id, locality.Id, priority: 2, isCurrentLocation: true));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsLocationPreferenceForUnknownGeography()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, _, _) = await SeedAsync(context);

            context.CandidateLocationPreferences.Add(CandidateLocationPreference.Create(profile.Id, Guid.NewGuid()));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsPreferencesForUnknownCandidateProfile()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (_, city, _) = await SeedAsync(context);

            context.CandidateWorkPreferences.Add(CandidateWorkPreference.Create(Guid.NewGuid()));
            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsExpectedSalaryRangeViolationBelowDomainGuard()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, _, _) = await SeedAsync(context);

            // Bypass the domain guard to prove the database check constraint also fails closed.
            await Assert.ThrowsAnyAsync<Exception>(async () =>
                await context.Database.ExecuteSqlRawAsync(
                    "INSERT INTO [CandidateWorkPreferences] " +
                    "([Id],[CandidateProfileId],[PreferredEngagementModesJson],[PreferredWorkModesJson],[PreferredShiftTypesJson]," +
                    "[ExpectedMonthlyMin],[ExpectedMonthlyMax],[CreatedAt]) " +
                    "VALUES ({0},{1},'[]','[]','[]',90000,10000,SYSUTCDATETIME())",
                    Guid.NewGuid(),
                    profile.Id));
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_CascadeDeletesPreferencesWhenCandidateProfileIsDeleted()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, city, locality) = await SeedAsync(context);

            context.CandidateWorkPreferences.Add(CandidateWorkPreference.Create(profile.Id));
            context.CandidateLocationPreferences.Add(CandidateLocationPreference.Create(profile.Id, city.Id));
            context.CandidateLocationPreferences.Add(CandidateLocationPreference.Create(profile.Id, locality.Id, priority: 2));
            await context.SaveChangesAsync();

            context.CandidateProfiles.Remove(profile);
            await context.SaveChangesAsync();

            Assert.Equal(0, await context.CandidateWorkPreferences.CountAsync(p => p.CandidateProfileId == profile.Id));
            Assert.Equal(0, await context.CandidateLocationPreferences.CountAsync(p => p.CandidateProfileId == profile.Id));
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_KeepsGeographyWhenLocationPreferenceIsDeleted()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, city, _) = await SeedAsync(context);

            var preference = CandidateLocationPreference.Create(profile.Id, city.Id);
            context.CandidateLocationPreferences.Add(preference);
            await context.SaveChangesAsync();

            context.CandidateLocationPreferences.Remove(preference);
            await context.SaveChangesAsync();

            var geographyStillExists = await context.Geographies.AsNoTracking().AnyAsync(g => g.Id == city.Id);
            Assert.True(geographyStillExists);
        }
        finally
        {
            await Task.CompletedTask;
        }
    }
}
