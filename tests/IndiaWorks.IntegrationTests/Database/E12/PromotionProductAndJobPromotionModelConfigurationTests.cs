using System;
using System.Linq;
using IndiaWorks.Domain.E12;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E12;

/// <summary>
/// EF Core Model configuration and relational mapping tests for PromotionProduct and JobPromotion (IW8-227 / PROMO-001).
/// </summary>
public sealed class PromotionProductAndJobPromotionModelConfigurationTests
{
    private readonly AppDbContext _metadataContext;

    public PromotionProductAndJobPromotionModelConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=Test_Metadata_Only;TrustServerCertificate=True;")
            .Options;

        _metadataContext = new AppDbContext(options);
    }

    [Fact]
    public void PromotionProduct_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _metadataContext.Model.FindEntityType(typeof(PromotionProduct));
        Assert.NotNull(entityType);

        Assert.Equal("PromotionProducts", entityType.GetTableName());
        Assert.Equal(nameof(PromotionProduct.Id), entityType.FindPrimaryKey()?.Properties.Single().Name);

        // Required scalar properties
        AssertRequired(entityType, nameof(PromotionProduct.PlacementType));
        AssertRequired(entityType, nameof(PromotionProduct.Duration));
        AssertRequired(entityType, nameof(PromotionProduct.CreditCost));
        AssertRequired(entityType, nameof(PromotionProduct.BoundedMaxBoost));
        AssertRequired(entityType, nameof(PromotionProduct.Status));

        // Precision & column types
        var creditCostProp = entityType.FindProperty(nameof(PromotionProduct.CreditCost))!;
        Assert.Equal("decimal(18,2)", creditCostProp.GetColumnType());

        // Nullable date schedule
        AssertNullable(entityType, nameof(PromotionProduct.StartDate));
        AssertNullable(entityType, nameof(PromotionProduct.EndDate));

        var startProp = entityType.FindProperty(nameof(PromotionProduct.StartDate))!;
        Assert.Equal(3, startProp.GetPrecision());

        var endProp = entityType.FindProperty(nameof(PromotionProduct.EndDate))!;
        Assert.Equal(3, endProp.GetPrecision());
    }

    [Fact]
    public void JobPromotion_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _metadataContext.Model.FindEntityType(typeof(JobPromotion));
        Assert.NotNull(entityType);

        Assert.Equal("JobPromotions", entityType.GetTableName());
        Assert.Equal(nameof(JobPromotion.Id), entityType.FindPrimaryKey()?.Properties.Single().Name);

        // Required properties
        AssertRequired(entityType, nameof(JobPromotion.JobPostingId));
        AssertRequired(entityType, nameof(JobPromotion.PromotionProductId));
        AssertRequired(entityType, nameof(JobPromotion.StartDate));
        AssertRequired(entityType, nameof(JobPromotion.EndDate));
        AssertRequired(entityType, nameof(JobPromotion.Status));

        // Dates precision
        var startProp = entityType.FindProperty(nameof(JobPromotion.StartDate))!;
        Assert.Equal(3, startProp.GetPrecision());

        var endProp = entityType.FindProperty(nameof(JobPromotion.EndDate))!;
        Assert.Equal(3, endProp.GetPrecision());

        // Foreign keys
        var fkJob = entityType.GetForeignKeys().FirstOrDefault(k => k.PrincipalEntityType.ClrType.Name == "JobPosting");
        Assert.NotNull(fkJob);
        Assert.Equal(DeleteBehavior.Restrict, fkJob.DeleteBehavior);

        var fkProduct = entityType.GetForeignKeys().FirstOrDefault(k => k.PrincipalEntityType.ClrType == typeof(PromotionProduct));
        Assert.NotNull(fkProduct);
        Assert.Equal(DeleteBehavior.Restrict, fkProduct.DeleteBehavior);

        // Indexes
        var indexes = entityType.GetIndexes().ToList();
        Assert.Contains(indexes, i => i.Properties.Any(p => p.Name == nameof(JobPromotion.PromotionProductId)));
        Assert.Contains(indexes, i => i.Properties.Any(p => p.Name == nameof(JobPromotion.Status)));

        // Composite active promotions index
        var compositeIndex = indexes.FirstOrDefault(i => i.GetDatabaseName() == "IX_JobPromotions_JobPostingId_Status_StartDate_EndDate");
        Assert.NotNull(compositeIndex);
        Assert.Equal(4, compositeIndex.Properties.Count);

        // Filtered unique constraint to prevent overlapping incompatible active promotions
        var uniqueActiveIndex = indexes.FirstOrDefault(i => i.GetDatabaseName() == "UQ_JobPromotions_Active_JobPostingId");
        Assert.NotNull(uniqueActiveIndex);
        Assert.True(uniqueActiveIndex.IsUnique);
        Assert.Equal("[Status] = 'Active'", uniqueActiveIndex.GetFilter());
    }

    private static void AssertRequired(IEntityType entityType, string propertyName)
    {
        var prop = entityType.FindProperty(propertyName);
        Assert.NotNull(prop);
        Assert.False(prop.IsNullable);
    }

    private static void AssertNullable(IEntityType entityType, string propertyName)
    {
        var prop = entityType.FindProperty(propertyName);
        Assert.NotNull(prop);
        Assert.True(prop.IsNullable);
    }
}
