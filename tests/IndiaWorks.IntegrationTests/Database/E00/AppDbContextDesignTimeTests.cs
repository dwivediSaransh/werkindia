using IndiaWorks.Domain.E00;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E00;

[Collection("Process configuration")]
public sealed class AppDbContextDesignTimeTests
{
    private const string DatabaseName = "IndiaWorks_Test_DesignTime";

    [Fact]
    public async Task DesignTimeFactory_AppliesMigrations_And_DatabaseRejectsDuplicatePrimaryKey()
    {
        await EnsureCleanEmptyDatabaseAsync(DatabaseName);

        var connectionString = $"Server=localhost;Database={DatabaseName};Trusted_Connection=True;TrustServerCertificate=True;";
        var previousConnectionString = Environment.GetEnvironmentVariable("ConnectionStrings__IndiaWorksDb");

        Environment.SetEnvironmentVariable("ConnectionStrings__IndiaWorksDb", connectionString);
        var context = new AppDbContextDesignTimeFactory().CreateDbContext([]);

        try
        {
            Assert.Equal("Microsoft.EntityFrameworkCore.SqlServer", context.Database.ProviderName);

            await context.Database.MigrateAsync();

            // After migrations, the model must match the current context exactly;
            // pending model changes would have already thrown above.
            context.ExampleEntities.Add(new ExampleEntity { Name = "valid" });
            await context.SaveChangesAsync();

            var duplicateInsert = """
                SET IDENTITY_INSERT [ExampleEntities] ON;
                INSERT INTO [ExampleEntities] ([Id], [Name]) VALUES (1, N'duplicate');
                SET IDENTITY_INSERT [ExampleEntities] OFF;
                """;

            await Assert.ThrowsAnyAsync<Exception>(() => context.Database.ExecuteSqlRawAsync(duplicateInsert));
        }
        finally
        {
            await context.DisposeAsync();
            await ForceDropDatabaseAsync(DatabaseName);
            Environment.SetEnvironmentVariable("ConnectionStrings__IndiaWorksDb", previousConnectionString);
        }
    }

    private static async Task EnsureCleanEmptyDatabaseAsync(string databaseName)
    {
        try
        {
            SqlConnection.ClearAllPools();
            var masterConnString = "Server=localhost;Database=master;Trusted_Connection=True;TrustServerCertificate=True;";
            await using var conn = new SqlConnection(masterConnString);
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $@"
                IF EXISTS (SELECT 1 FROM sys.databases WHERE name = '{databaseName}')
                BEGIN
                    ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{databaseName}];
                END
                CREATE DATABASE [{databaseName}];";
            await cmd.ExecuteNonQueryAsync();
        }
        catch
        {
            // Best effort setup against local SQL Server
        }
    }

    private static async Task ForceDropDatabaseAsync(string databaseName)
    {
        try
        {
            SqlConnection.ClearAllPools();
            var masterConnString = "Server=localhost;Database=master;Trusted_Connection=True;TrustServerCertificate=True;";
            await using var conn = new SqlConnection(masterConnString);
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $@"
                IF EXISTS (SELECT 1 FROM sys.databases WHERE name = '{databaseName}')
                BEGIN
                    ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{databaseName}];
                END";
            await cmd.ExecuteNonQueryAsync();
        }
        catch
        {
            // Best effort cleanup against local SQL Server
        }
    }
}
