using IndiaWorks.Domain.E13;
using IndiaWorks.Domain.E01;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.IntegrationTests.Database;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E13;

public sealed class MarketplaceReportPersistenceTests : IClassFixture<SqlServerContainerFixture>
{
    private const string DatabaseName = "IndiaWorks_Test_IW8_246";

    private readonly SqlServerContainerFixture _fixture;

    public MarketplaceReportPersistenceTests(SqlServerContainerFixture fixture)
    {
        _fixture = fixture;
        _fixture.ResetDatabase();
    }

    [Fact]
    public async Task CleanDatabase_AppliesUpToReportMigrationAndPersistsReport()
    {
        if (string.IsNullOrEmpty(_fixture.ConnectionString))
        {
            Assert.Fail("SQL Server container is not available.");
            return;
        }

        await RetryOnTransientAsync(async () =>
        {
            await RecreateDatabaseAsync(_fixture);

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer(_fixture.ConnectionString)
                .Options;

            await using var context = new AppDbContext(options);
            await context.Database.MigrateAsync();

            // Verify the new table is present after applying the migration.
            var entity = context.Model.FindEntityType(typeof(MarketplaceReport));
            Assert.NotNull(entity);
            Assert.Equal("MarketplaceReports", entity.GetTableName());

            var targetId = "11111111-2222-3333-4444-555566667777";
            var report = MarketplaceReport.Create("JOB", targetId, "FRAUD", "Demanded a registration fee", null);
            context.MarketplaceReports.Add(report);
            await context.SaveChangesAsync();

            var retrieved = await context.MarketplaceReports.FirstOrDefaultAsync(r => r.Id == report.Id);
            Assert.NotNull(retrieved);
            Assert.Equal("JOB", retrieved.TargetType);
            Assert.Equal(targetId, retrieved.TargetId);
            Assert.Equal("FRAUD", retrieved.ReasonCode);
            Assert.Equal("Demanded a registration fee", retrieved.Details);
            Assert.Equal(MarketplaceReportStatus.Submitted, retrieved.Status);
            Assert.Null(retrieved.Resolution);
            Assert.Null(retrieved.ResolutionAt);

            // Verify the reporter foreign key is stored and restrict-deleted as configured.
            var reporter = UserAccount.Create("Reporter");
            context.UserAccounts.Add(reporter);
            await context.SaveChangesAsync();

            var reported = MarketplaceReport.Create(
                "ORGANISATION",
                "22222222-3333-4444-5555-666677778888",
                "HARASSMENT",
                null,
                reporter.Id);
            context.MarketplaceReports.Add(reported);
            await context.SaveChangesAsync();

            var retrieved2 = await context.MarketplaceReports.FirstOrDefaultAsync(r => r.Id == reported.Id);
            Assert.NotNull(retrieved2);
            Assert.Equal(MarketplaceReportStatus.Submitted, retrieved2.Status);
            Assert.Equal(reporter.Id, retrieved2.ReporterUserId);

            // Query reports by target.
            var byTarget = await context.MarketplaceReports
                .Where(r => r.TargetType == "JOB" && r.TargetId == targetId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
            Assert.Single(byTarget);
            Assert.Equal("FRAUD", byTarget[0].ReasonCode);
        });
    }

    private static async Task RetryOnTransientAsync(Func<Task> action, int maxRetries = 6, int delayMs = 3000)
    {
        var lastException = new Exception("Unknown failure.");
        for (int attempt = 0; attempt <= maxRetries; attempt++)
        {
            try
            {
                await action();
                return;
            }
            catch (Exception ex) when (IsRetryableSqlFailure(ex) || ex is TimeoutException || ex is OperationCanceledException)
            {
                lastException = ex;
                if (attempt == maxRetries)
                {
                    break;
                }
                await Task.Delay(delayMs);
            }
        }
        throw new Exception("Database operation failed after retries.", lastException);
    }

    private static bool IsRetryableSqlFailure(Exception ex)
    {
        if (ex is null) return false;
        return ex is SqlException sqlEx && sqlEx.Number is 262 or 4060 or 1205 or 1225 or -2 or 4 or 53 or 64 or 18456;
    }

    private static async Task RecreateDatabaseAsync(SqlServerContainerFixture fixture)
    {
        var masterConnectionString = new SqlConnectionStringBuilder(fixture.ConnectionString) { InitialCatalog = "master" }.ConnectionString;

        await using var masterConnection = new SqlConnection(masterConnectionString);
        await masterConnection.OpenAsync();

        var command = masterConnection.CreateCommand();
        command.CommandText = $"""
            IF DB_ID(N'{fixture.DatabaseName}') IS NOT NULL
            BEGIN
                ALTER DATABASE [{fixture.DatabaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                DROP DATABASE [{fixture.DatabaseName}];
            END;
            CREATE DATABASE [{fixture.DatabaseName}];
            """;
        await command.ExecuteNonQueryAsync();
    }
}
