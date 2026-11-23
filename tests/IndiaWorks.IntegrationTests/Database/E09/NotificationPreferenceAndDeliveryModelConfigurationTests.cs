using System;
using System.Linq;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E09;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E09;

/// <summary>
/// EF Core Model configuration and relational mapping tests for NotificationPreference and NotificationDelivery (IW8-234 / NOTIF-001).
/// </summary>
public sealed class NotificationPreferenceAndDeliveryModelConfigurationTests
{
    private readonly AppDbContext _metadataContext;

    public NotificationPreferenceAndDeliveryModelConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=Test_Metadata_Only;TrustServerCertificate=True;")
            .Options;

        _metadataContext = new AppDbContext(options);
    }

    [Fact]
    public void NotificationPreference_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _metadataContext.Model.FindEntityType(typeof(NotificationPreference));
        Assert.NotNull(entityType);

        Assert.Equal("NotificationPreference", entityType.GetTableName());
        Assert.Equal("dbo", entityType.GetSchema());
        Assert.Equal(nameof(NotificationPreference.Id), entityType.FindPrimaryKey()?.Properties.Single().Name);

        // Required properties
        var idProp = entityType.FindProperty(nameof(NotificationPreference.Id))!;
        Assert.False(idProp.IsNullable);

        var candidateIdProp = entityType.FindProperty(nameof(NotificationPreference.CandidateProfileId))!;
        Assert.False(candidateIdProp.IsNullable);

        var purposeProp = entityType.FindProperty(nameof(NotificationPreference.Purpose))!;
        Assert.False(purposeProp.IsNullable);
        Assert.Equal(NotificationPreference.MaxPurposeLength, purposeProp.GetMaxLength());

        var channelProp = entityType.FindProperty(nameof(NotificationPreference.Channel))!;
        Assert.False(channelProp.IsNullable);
        Assert.Equal(NotificationPreference.MaxChannelLength, channelProp.GetMaxLength());
        Assert.False(channelProp.IsUnicode());

        var isOptInProp = entityType.FindProperty(nameof(NotificationPreference.IsOptIn))!;
        Assert.False(isOptInProp.IsNullable);

        var createdAtProp = entityType.FindProperty(nameof(NotificationPreference.CreatedAt))!;
        Assert.False(createdAtProp.IsNullable);
        Assert.Equal(3, createdAtProp.GetPrecision());

        // Nullable properties
        var updatedAtProp = entityType.FindProperty(nameof(NotificationPreference.UpdatedAt))!;
        Assert.True(updatedAtProp.IsNullable);
        Assert.Equal(3, updatedAtProp.GetPrecision());

        // Foreign keys
        var fkCandidate = entityType.GetForeignKeys()
            .FirstOrDefault(k => k.PrincipalEntityType.ClrType == typeof(CandidateProfile));
        Assert.NotNull(fkCandidate);
        Assert.Equal(DeleteBehavior.Cascade, fkCandidate.DeleteBehavior);

        // Unique index UQ_NotificationPreference_Candidate_Purpose_Channel
        var uniqueIndex = entityType.GetIndexes()
            .FirstOrDefault(i => i.GetDatabaseName() == "UQ_NotificationPreference_Candidate_Purpose_Channel");
        Assert.NotNull(uniqueIndex);
        Assert.True(uniqueIndex.IsUnique);
        Assert.Equal(3, uniqueIndex.Properties.Count);
        Assert.Equal(nameof(NotificationPreference.CandidateProfileId), uniqueIndex.Properties[0].Name);
        Assert.Equal(nameof(NotificationPreference.Purpose), uniqueIndex.Properties[1].Name);
        Assert.Equal(nameof(NotificationPreference.Channel), uniqueIndex.Properties[2].Name);
    }

    [Fact]
    public void NotificationDelivery_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _metadataContext.Model.FindEntityType(typeof(NotificationDelivery));
        Assert.NotNull(entityType);

        Assert.Equal("NotificationDelivery", entityType.GetTableName());
        Assert.Equal("dbo", entityType.GetSchema());
        Assert.Equal(nameof(NotificationDelivery.Id), entityType.FindPrimaryKey()?.Properties.Single().Name);

        // Required properties
        var idProp = entityType.FindProperty(nameof(NotificationDelivery.Id))!;
        Assert.False(idProp.IsNullable);

        var prefIdProp = entityType.FindProperty(nameof(NotificationDelivery.NotificationPreferenceId))!;
        Assert.False(prefIdProp.IsNullable);

        var channelProp = entityType.FindProperty(nameof(NotificationDelivery.Channel))!;
        Assert.False(channelProp.IsNullable);
        Assert.Equal(NotificationDelivery.MaxChannelLength, channelProp.GetMaxLength());
        Assert.False(channelProp.IsUnicode());

        var statusProp = entityType.FindProperty(nameof(NotificationDelivery.Status))!;
        Assert.False(statusProp.IsNullable);
        Assert.Equal(NotificationDelivery.MaxStatusLength, statusProp.GetMaxLength());
        Assert.False(statusProp.IsUnicode());

        var createdAtProp = entityType.FindProperty(nameof(NotificationDelivery.CreatedAt))!;
        Assert.False(createdAtProp.IsNullable);
        Assert.Equal(3, createdAtProp.GetPrecision());

        // Nullable properties
        var providerMsgIdProp = entityType.FindProperty(nameof(NotificationDelivery.ProviderMessageId))!;
        Assert.True(providerMsgIdProp.IsNullable);
        Assert.Equal(NotificationDelivery.MaxProviderMessageIdLength, providerMsgIdProp.GetMaxLength());

        var sentAtProp = entityType.FindProperty(nameof(NotificationDelivery.SentAt))!;
        Assert.True(sentAtProp.IsNullable);
        Assert.Equal(3, sentAtProp.GetPrecision());

        var deliveredAtProp = entityType.FindProperty(nameof(NotificationDelivery.DeliveredAt))!;
        Assert.True(deliveredAtProp.IsNullable);
        Assert.Equal(3, deliveredAtProp.GetPrecision());

        var openedAtProp = entityType.FindProperty(nameof(NotificationDelivery.OpenedAt))!;
        Assert.True(openedAtProp.IsNullable);
        Assert.Equal(3, openedAtProp.GetPrecision());

        var clickedAtProp = entityType.FindProperty(nameof(NotificationDelivery.ClickedAt))!;
        Assert.True(clickedAtProp.IsNullable);
        Assert.Equal(3, clickedAtProp.GetPrecision());

        var errorMsgProp = entityType.FindProperty(nameof(NotificationDelivery.ErrorMessage))!;
        Assert.True(errorMsgProp.IsNullable);
        Assert.Equal(NotificationDelivery.MaxErrorMessageLength, errorMsgProp.GetMaxLength());

        // Foreign keys
        var fkPref = entityType.GetForeignKeys()
            .FirstOrDefault(k => k.PrincipalEntityType.ClrType == typeof(NotificationPreference));
        Assert.NotNull(fkPref);
        Assert.Equal(DeleteBehavior.Cascade, fkPref.DeleteBehavior);

        // Indexes
        var indexes = entityType.GetIndexes().ToList();

        var prefCreatedIndex = indexes.FirstOrDefault(i => i.GetDatabaseName() == "IX_NotificationDelivery_Preference_CreatedAt");
        Assert.NotNull(prefCreatedIndex);
        Assert.Equal(2, prefCreatedIndex.Properties.Count);
        Assert.Equal(nameof(NotificationDelivery.NotificationPreferenceId), prefCreatedIndex.Properties[0].Name);
        Assert.Equal(nameof(NotificationDelivery.CreatedAt), prefCreatedIndex.Properties[1].Name);

        var channelStatusCreatedIndex = indexes.FirstOrDefault(i => i.GetDatabaseName() == "IX_NotificationDelivery_Channel_Status_CreatedAt");
        Assert.NotNull(channelStatusCreatedIndex);
        Assert.Equal(3, channelStatusCreatedIndex.Properties.Count);
        Assert.Equal(nameof(NotificationDelivery.Channel), channelStatusCreatedIndex.Properties[0].Name);
        Assert.Equal(nameof(NotificationDelivery.Status), channelStatusCreatedIndex.Properties[1].Name);
        Assert.Equal(nameof(NotificationDelivery.CreatedAt), channelStatusCreatedIndex.Properties[2].Name);
    }
}
