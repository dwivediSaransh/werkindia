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
    public const string DatabaseName = "IndiaWorks_Test_E06";
    public string ConnectionString { get; } =
        $"Server=localhost;Database={DatabaseName};Trusted_Connection=True;TrustServerCertificate=True;";

    public async Task InitializeAsync()
    {
        await ForceDropDatabasesAsync();

        var previousConnectionString = Environment.GetEnvironmentVariable("ConnectionStrings__IndiaWorksDb");
        Environment.SetEnvironmentVariable("ConnectionStrings__IndiaWorksDb", ConnectionString);

        await using var context = new AppDbContextDesignTimeFactory().CreateDbContext([]);
        Environment.SetEnvironmentVariable("ConnectionStrings__IndiaWorksDb", previousConnectionString);

        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await ForceDropDatabasesAsync();
    }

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

    public static async Task ForceDropDatabasesAsync()
    {
        try
        {
            SqlConnection.ClearAllPools();
            var masterConnectionString = "Server=localhost;Database=master;Trusted_Connection=True;TrustServerCertificate=True;";
            await using var connection = new SqlConnection(masterConnectionString);
            await connection.OpenAsync();

            await using var cmd = connection.CreateCommand();
            cmd.CommandText = @"
                DECLARE @sql NVARCHAR(MAX) = N'';
                SELECT @sql += N'ALTER DATABASE [' + name + N'] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [' + name + N']; '
                FROM sys.databases
                WHERE (name = 'IndiaWorks_Test_E06' OR name = 'IndiaWorks_Test_DesignTime' OR name LIKE 'IndiaWorks_Test_%')
                  AND name NOT IN ('IndiaWorksDb', 'IndiaWorks_Test');
                IF LEN(@sql) > 0
                BEGIN
                    EXEC sp_executesql @sql;
                END";
            await cmd.ExecuteNonQueryAsync();
        }
        catch
        {
            // Best effort cleanup against local SQL Server
        }
    }
}
