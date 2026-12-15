using System;
using System.Linq;
using IndiaWorks.Domain.E15;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E15;

public sealed class QueryPlanReviewModelConfigurationTests
{
    private readonly AppDbContext _context;

    public QueryPlanReviewModelConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=Test_Metadata_Only;TrustServerCertificate=True;")
            .Options;

        _context = new AppDbContext(options);
    }

    [Fact]
    public void QueryPlanReviewLog_ModelConfiguration_MatchesSchemaAndIndexRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(QueryPlanReviewLog));
        Assert.NotNull(entityType);

        Assert.Equal("QueryPlanReviewLogs", entityType.GetTableName());
        Assert.Equal("analytics", entityType.GetSchema());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(QueryPlanReviewLog.Id), primaryKey.Properties.Single().Name);

        var queryKey = entityType.FindProperty(nameof(QueryPlanReviewLog.QueryKey));
        Assert.NotNull(queryKey);
        Assert.False(queryKey.IsNullable);
        Assert.Equal(128, queryKey.GetMaxLength());

        var category = entityType.FindProperty(nameof(QueryPlanReviewLog.Category));
        Assert.NotNull(category);
        Assert.False(category.IsNullable);
        Assert.Equal(64, category.GetMaxLength());

        var targetTable = entityType.FindProperty(nameof(QueryPlanReviewLog.TargetTable));
        Assert.NotNull(targetTable);
        Assert.False(targetTable.IsNullable);

        var indexes = entityType.GetIndexes().ToList();
        Assert.Contains(indexes, i => i.Properties.Any(p => p.Name == nameof(QueryPlanReviewLog.QueryKey)));
        Assert.Contains(indexes, i => i.Properties.Any(p => p.Name == nameof(QueryPlanReviewLog.Category)));
    }

    [Fact]
    public void QueryPlanReviewLog_Create_ValidInputs_InitializesEntityProperly()
    {
        var log = QueryPlanReviewLog.Create(
            queryKey: "JobSearch_FacetFilter",
            category: "JobSearch",
            targetTable: "JobSearchProjections",
            estimatedCost: 1.25m,
            indexRecommendation: "IX_JobSearchProjections_Status_City_State",
            indexApplied: true);

        Assert.NotEqual(Guid.Empty, log.Id);
        Assert.Equal("JobSearch_FacetFilter", log.QueryKey);
        Assert.Equal("JobSearch", log.Category);
        Assert.Equal("JobSearchProjections", log.TargetTable);
        Assert.Equal(1.25m, log.EstimatedCost);
        Assert.Equal("IX_JobSearchProjections_Status_City_State", log.IndexRecommendation);
        Assert.True(log.IndexApplied);
        Assert.True(log.ReviewedAt <= DateTime.UtcNow);
    }

    [Fact]
    public void QueryPlanReviewLog_Create_EmptyRequiredFields_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            QueryPlanReviewLog.Create("", "Cat", "Table", 1m, "rec"));
        Assert.Throws<ArgumentException>(() =>
            QueryPlanReviewLog.Create("Key", "", "Table", 1m, "rec"));
        Assert.Throws<ArgumentException>(() =>
            QueryPlanReviewLog.Create("Key", "Cat", "", 1m, "rec"));
    }

    [Fact]
    public void QueryPlanReviewLog_DoesNotExposePIIOrSecrets()
    {
        // AC5: Verify no sensitive contact or credential fields in QueryPlanReviewLog
        var properties = typeof(QueryPlanReviewLog).GetProperties();
        foreach (var p in properties)
        {
            var name = p.Name.ToLowerInvariant();
            Assert.DoesNotContain("phone", name);
            Assert.DoesNotContain("email", name);
            Assert.DoesNotContain("password", name);
            Assert.DoesNotContain("secret", name);
            Assert.DoesNotContain("aadhaar", name);
            Assert.DoesNotContain("pan", name);
        }
    }
}
