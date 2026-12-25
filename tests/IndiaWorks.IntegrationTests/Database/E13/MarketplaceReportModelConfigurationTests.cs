using IndiaWorks.Domain.E13;
using IndiaWorks.Domain.E01;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.IntegrationTests.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E13;

/// <summary>
/// EF Core model configuration and relational mapping tests for MarketplaceReport (IW8-246).
/// </summary>
public sealed class MarketplaceReportModelConfigurationTests : IClassFixture<SqlServerContainerFixture>
{
    private readonly SqlServerContainerFixture _fixture;

    public MarketplaceReportModelConfigurationTests(SqlServerContainerFixture fixture)
    {
        _fixture = fixture;
        _fixture.ResetDatabase();
    }

    [Fact]
    public void MarketplaceReport_ModelConfiguration_MatchesSchemaRequirements()
    {
        if (!string.IsNullOrEmpty(_fixture.ConnectionString))
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer(_fixture.ConnectionString)
                .Options;

            using var context = new AppDbContext(options);
            var entity = context.Model.FindEntityType(typeof(MarketplaceReport))!;

            Assert.Equal("MarketplaceReports", entity.GetTableName());
            Assert.Equal(nameof(MarketplaceReport.Id), entity.FindPrimaryKey()?.Properties.Single().Name);

            // Required properties
            var idProp = entity.FindProperty(nameof(MarketplaceReport.Id))!;
            Assert.False(idProp.IsNullable);
            Assert.Contains("uniqueidentifier", idProp.GetColumnType());

            var targetTypeProp = entity.FindProperty(nameof(MarketplaceReport.TargetType))!;
            Assert.False(targetTypeProp.IsNullable);
            Assert.Equal(50, targetTypeProp.GetMaxLength());

            var targetIdProp = entity.FindProperty(nameof(MarketplaceReport.TargetId))!;
            Assert.False(targetIdProp.IsNullable);
            Assert.Equal(200, targetIdProp.GetMaxLength());

            var reasonCodeProp = entity.FindProperty(nameof(MarketplaceReport.ReasonCode))!;
            Assert.False(reasonCodeProp.IsNullable);
            Assert.Equal(50, reasonCodeProp.GetMaxLength());

            var detailsProp = entity.FindProperty(nameof(MarketplaceReport.Details))!;
            Assert.True(detailsProp.IsNullable);
            Assert.Equal(2000, detailsProp.GetMaxLength());

            var reporterUserIdProp = entity.FindProperty(nameof(MarketplaceReport.ReporterUserId))!;
            Assert.True(reporterUserIdProp.IsNullable);

            var statusProp = entity.FindProperty(nameof(MarketplaceReport.Status))!;
            Assert.False(statusProp.IsNullable);
            Assert.Equal(20, statusProp.GetMaxLength());

            var resolutionProp = entity.FindProperty(nameof(MarketplaceReport.Resolution))!;
            Assert.True(resolutionProp.IsNullable);
            Assert.Equal(2000, resolutionProp.GetMaxLength());

            var resolutionAtProp = entity.FindProperty(nameof(MarketplaceReport.ResolutionAt))!;
            Assert.True(resolutionAtProp.IsNullable);

            var createdAtProp = entity.FindProperty(nameof(MarketplaceReport.CreatedAt))!;
            Assert.False(createdAtProp.IsNullable);
            Assert.Equal(3, createdAtProp.GetPrecision());

            var updatedAtProp = entity.FindProperty(nameof(MarketplaceReport.UpdatedAt))!;
            Assert.False(updatedAtProp.IsNullable);
            Assert.Equal(3, updatedAtProp.GetPrecision());

            // Foreign keys
            var fkReporter = entity.GetForeignKeys()
                .FirstOrDefault(f => f.PrincipalEntityType.ClrType == typeof(UserAccount));
            Assert.NotNull(fkReporter);
            Assert.Equal(DeleteBehavior.Restrict, fkReporter.DeleteBehavior);

            // Indexes
            var indexes = entity.GetIndexes().ToList();

            var statusIndex = indexes.FirstOrDefault(i => i.GetDatabaseName() == "IX_MarketplaceReports_Status");
            Assert.NotNull(statusIndex);

            var targetIndex = indexes.FirstOrDefault(i =>
                i.Properties.Count == 2 &&
                i.Properties.Any(p => p.Name == nameof(MarketplaceReport.TargetType)) &&
                i.Properties.Any(p => p.Name == nameof(MarketplaceReport.TargetId)));
            Assert.NotNull(targetIndex);
        }
        else
        {
            Assert.Fail("SQL Server container is not available.");
        }
    }
}
