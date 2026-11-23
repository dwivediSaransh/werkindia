using System;
using System.Linq;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E12;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E12;

/// <summary>
/// EF Core Model configuration and relational mapping tests for PromotionAttributionEvent (IW8-231 / PROMO-005).
/// </summary>
public sealed class PromotionAttributionEventModelConfigurationTests
{
    private readonly AppDbContext _metadataContext;

    public PromotionAttributionEventModelConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=Test_Metadata_Only;TrustServerCertificate=True;")
            .Options;

        _metadataContext = new AppDbContext(options);
    }

    [Fact]
    public void PromotionAttributionEvent_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _metadataContext.Model.FindEntityType(typeof(PromotionAttributionEvent));
        Assert.NotNull(entityType);

        Assert.Equal("PromotionAttributionEvents", entityType.GetTableName());
        Assert.Equal(nameof(PromotionAttributionEvent.Id), entityType.FindPrimaryKey()?.Properties.Single().Name);

        // Required properties
        var idProp = entityType.FindProperty(nameof(PromotionAttributionEvent.Id))!;
        Assert.False(idProp.IsNullable);

        var promoIdProp = entityType.FindProperty(nameof(PromotionAttributionEvent.JobPromotionId))!;
        Assert.False(promoIdProp.IsNullable);

        var eventTypeProp = entityType.FindProperty(nameof(PromotionAttributionEvent.EventType))!;
        Assert.False(eventTypeProp.IsNullable);
        Assert.Equal(20, eventTypeProp.GetMaxLength());

        var occurredAtProp = entityType.FindProperty(nameof(PromotionAttributionEvent.OccurredAt))!;
        Assert.False(occurredAtProp.IsNullable);
        Assert.Equal(3, occurredAtProp.GetPrecision());

        // Nullable properties
        var candidateProfileIdProp = entityType.FindProperty(nameof(PromotionAttributionEvent.CandidateProfileId))!;
        Assert.True(candidateProfileIdProp.IsNullable);

        var sessionIdProp = entityType.FindProperty(nameof(PromotionAttributionEvent.SessionId))!;
        Assert.True(sessionIdProp.IsNullable);

        // Foreign keys
        var fkPromo = entityType.GetForeignKeys().FirstOrDefault(k => k.PrincipalEntityType.ClrType == typeof(JobPromotion));
        Assert.NotNull(fkPromo);
        Assert.Equal(DeleteBehavior.Restrict, fkPromo.DeleteBehavior);

        var fkCandidate = entityType.GetForeignKeys().FirstOrDefault(k => k.PrincipalEntityType.ClrType == typeof(CandidateProfile));
        Assert.NotNull(fkCandidate);
        Assert.Equal(DeleteBehavior.Restrict, fkCandidate.DeleteBehavior);

        // Indexes
        var indexes = entityType.GetIndexes().ToList();

        // IX_PromoAttr_Promo_Event: (JobPromotionId, EventType, OccurredAt)
        var promoEventIndex = indexes.FirstOrDefault(i => i.GetDatabaseName() == "IX_PromoAttr_Promo_Event");
        Assert.NotNull(promoEventIndex);
        Assert.Equal(3, promoEventIndex.Properties.Count);
        Assert.Equal(nameof(PromotionAttributionEvent.JobPromotionId), promoEventIndex.Properties[0].Name);
        Assert.Equal(nameof(PromotionAttributionEvent.EventType), promoEventIndex.Properties[1].Name);
        Assert.Equal(nameof(PromotionAttributionEvent.OccurredAt), promoEventIndex.Properties[2].Name);

        // CandidateProfileId index
        var candidateIndex = indexes.FirstOrDefault(i => i.Properties.Any(p => p.Name == nameof(PromotionAttributionEvent.CandidateProfileId)));
        Assert.NotNull(candidateIndex);
    }
}
