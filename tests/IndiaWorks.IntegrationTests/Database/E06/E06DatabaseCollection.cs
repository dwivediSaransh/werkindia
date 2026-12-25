using IndiaWorks.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E06;

[CollectionDefinition(E06DatabaseCollection.Name)]
public sealed class E06DatabaseCollection : ICollectionFixture<E06DatabaseFixture>
{
    public const string Name = "E06Database";
}

public sealed class E06DatabaseFixture : IAsyncLifetime
{
    private readonly SqlServerContainerFixture database = new();
    public string ConnectionString => database.ConnectionString;

    public async Task InitializeAsync()
    {
        await database.InitializeAsync();
        await using var context = CreateContext();
        await context.Database.MigrateAsync();
    }

    public Task DisposeAsync() => database.DisposeAsync();

    public AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;
        return new AppDbContext(options);
    }

    public async Task<AppDbContext> GetCleanContextAsync()
    {
        await ResetDatabaseAsync();
        return CreateContext();
    }

    public async Task ResetDatabaseAsync()
    {
        await using var context = CreateContext();
        await context.CandidateConsents.ExecuteDeleteAsync();
        await context.CandidateWorkPreferences.ExecuteDeleteAsync();
        await context.CandidateLocationPreferences.ExecuteDeleteAsync();
        await context.CandidateAssets.ExecuteDeleteAsync();
        await context.CandidateCredentials.ExecuteDeleteAsync();
        await context.CandidateLanguages.ExecuteDeleteAsync();
        await context.CandidateSkills.ExecuteDeleteAsync();
        await context.CandidateEducations.ExecuteDeleteAsync();
        await context.CandidateOccupations.ExecuteDeleteAsync();
        await context.CandidateProfiles.ExecuteDeleteAsync();
        await context.UserAccounts.ExecuteDeleteAsync();
        await context.Specialisations.ExecuteDeleteAsync();
        await context.Roles.ExecuteDeleteAsync();
        await context.JobFamilies.ExecuteDeleteAsync();
        await context.TaxonomyVersions.ExecuteDeleteAsync();
        await context.Skills.ExecuteDeleteAsync();
        await context.AssetTypes.ExecuteDeleteAsync();
        await context.CredentialTypes.ExecuteDeleteAsync();
        await context.Geographies.ExecuteDeleteAsync();
    }

}
