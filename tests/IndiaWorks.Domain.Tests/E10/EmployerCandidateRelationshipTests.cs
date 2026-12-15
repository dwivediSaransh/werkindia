using System;
using IndiaWorks.Domain.E10;
using Xunit;

namespace IndiaWorks.Domain.Tests.E10;

public sealed class EmployerCandidateRelationshipTests
{
    [Fact]
    public void Create_ValidParameters_InstantiatesWithDefaults()
    {
        // Arrange
        var orgId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var now = new DateTime(2026, 10, 14, 12, 0, 0, DateTimeKind.Utc);

        // Act
        var rel = EmployerCandidateRelationship.Create(
            orgId,
            candidateId,
            interactionTime: now);

        // Assert
        Assert.NotEqual(Guid.Empty, rel.Id);
        Assert.Equal(orgId, rel.OrganisationId);
        Assert.Equal(candidateId, rel.CandidateProfileId);
        Assert.Equal(RelationshipStage.New, rel.Stage);
        Assert.Equal(RelationshipSource.Application, rel.Source);
        Assert.Null(rel.OwnerUserAccountId);
        Assert.Equal(now, rel.FirstInteractionAt);
        Assert.Equal(now, rel.LastInteractionAt);
        Assert.False(rel.DoNotContact);
        Assert.Null(rel.BlockedAt);
        Assert.Equal(now, rel.CreatedAt);
        Assert.Equal(now, rel.UpdatedAt);
    }

    [Fact]
    public void Create_EmptyOrganisationId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            EmployerCandidateRelationship.Create(Guid.Empty, Guid.NewGuid()));
    }

    [Fact]
    public void Create_EmptyCandidateProfileId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            EmployerCandidateRelationship.Create(Guid.NewGuid(), Guid.Empty));
    }

    [Fact]
    public void Create_InvalidStage_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            EmployerCandidateRelationship.Create(Guid.NewGuid(), Guid.NewGuid(), stage: "INVALID_STAGE"));
    }

    [Fact]
    public void Create_InvalidSource_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            EmployerCandidateRelationship.Create(Guid.NewGuid(), Guid.NewGuid(), source: "INVALID_SOURCE"));
    }

    [Fact]
    public void UpdateStage_ValidStage_UpdatesStageAndAdvancesInteractionTime()
    {
        // Arrange
        var rel = EmployerCandidateRelationship.Create(Guid.NewGuid(), Guid.NewGuid());
        var newTime = DateTime.UtcNow.AddHours(2);

        // Act
        rel.UpdateStage(RelationshipStage.Screening, newTime);

        // Assert
        Assert.Equal(RelationshipStage.Screening, rel.Stage);
        Assert.Equal(newTime, rel.LastInteractionAt);
    }

    [Fact]
    public void UpdateStage_InvalidStage_ThrowsArgumentException()
    {
        var rel = EmployerCandidateRelationship.Create(Guid.NewGuid(), Guid.NewGuid());
        Assert.Throws<ArgumentException>(() => rel.UpdateStage("UNKNOWN_STAGE"));
    }

    [Fact]
    public void AssignOwner_SetsOwnerUserAccountId()
    {
        // Arrange
        var rel = EmployerCandidateRelationship.Create(Guid.NewGuid(), Guid.NewGuid());
        var ownerId = Guid.NewGuid();

        // Act
        rel.AssignOwner(ownerId);

        // Assert
        Assert.Equal(ownerId, rel.OwnerUserAccountId);

        // Clear owner
        rel.AssignOwner(null);
        Assert.Null(rel.OwnerUserAccountId);
    }

    [Fact]
    public void RecordInteraction_AdvancesLastInteractionTime()
    {
        // Arrange
        var t0 = new DateTime(2026, 10, 14, 10, 0, 0, DateTimeKind.Utc);
        var rel = EmployerCandidateRelationship.Create(Guid.NewGuid(), Guid.NewGuid(), interactionTime: t0);
        var t1 = t0.AddDays(1);

        // Act
        rel.RecordInteraction(t1);

        // Assert
        Assert.Equal(t0, rel.FirstInteractionAt);
        Assert.Equal(t1, rel.LastInteractionAt);
    }

    [Fact]
    public void SetDoNotContact_TogglesFlag()
    {
        // Arrange
        var rel = EmployerCandidateRelationship.Create(Guid.NewGuid(), Guid.NewGuid());
        Assert.False(rel.DoNotContact);

        // Act
        rel.SetDoNotContact(true);
        Assert.True(rel.DoNotContact);

        rel.SetDoNotContact(false);
        Assert.False(rel.DoNotContact);
    }

    [Fact]
    public void Block_And_Unblock_ManagesBlockedAtAndDoNotContact()
    {
        // Arrange
        var rel = EmployerCandidateRelationship.Create(Guid.NewGuid(), Guid.NewGuid());
        var blockTime = DateTime.UtcNow;

        // Act - Block
        rel.Block(blockTime);

        // Assert
        Assert.Equal(blockTime, rel.BlockedAt);
        Assert.True(rel.DoNotContact);

        // Act - Unblock
        rel.Unblock();

        // Assert
        Assert.Null(rel.BlockedAt);
    }
}
