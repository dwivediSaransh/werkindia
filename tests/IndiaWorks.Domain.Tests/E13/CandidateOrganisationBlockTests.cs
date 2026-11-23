using IndiaWorks.Domain.E13;
using Xunit;

namespace IndiaWorks.Domain.Tests.E13;

public sealed class CandidateOrganisationBlockTests
{
    private readonly Guid _organisationId = Guid.NewGuid();
    private readonly Guid _candidateProfileId = Guid.NewGuid();
    private readonly Guid _initiatorUserId = Guid.NewGuid();

    [Fact]
    public void Create_WithValidParameters_SetsPropertiesCorrectly()
    {
        var block = CandidateOrganisationBlock.Create(
            organisationId: _organisationId,
            candidateProfileId: _candidateProfileId,
            initiatorUserId: _initiatorUserId,
            reason: "Test reason",
            status: CandidateOrganisationBlockStatus.Active);

        Assert.NotEqual(Guid.Empty, block.Id);
        Assert.Equal(_organisationId, block.OrganisationId);
        Assert.Equal(_candidateProfileId, block.CandidateProfileId);
        Assert.Equal(_initiatorUserId, block.InitiatorUserId);
        Assert.Equal("Test reason", block.Reason);
        Assert.Equal(CandidateOrganisationBlockStatus.Active, block.Status);
        Assert.True(block.CreatedAt <= DateTime.UtcNow);
        Assert.True(block.UpdatedAt <= DateTime.UtcNow);
    }

    [Fact]
    public void Create_WithDefaultReason_IsNull()
    {
        var block = CandidateOrganisationBlock.Create(
            organisationId: _organisationId,
            candidateProfileId: _candidateProfileId,
            initiatorUserId: _initiatorUserId);

        Assert.Null(block.Reason);
    }

    [Fact]
    public void Create_WithEmptyOrganisationId_ThrowsArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            CandidateOrganisationBlock.Create(
                organisationId: Guid.Empty,
                candidateProfileId: _candidateProfileId,
                initiatorUserId: _initiatorUserId));
        Assert.Equal("organisationId", exception.ParamName);
    }

    [Fact]
    public void Create_EmptyCandidateProfileId_ThrowsArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            CandidateOrganisationBlock.Create(
                organisationId: _organisationId,
                candidateProfileId: Guid.Empty,
                initiatorUserId: _initiatorUserId));
        Assert.Equal("candidateProfileId", exception.ParamName);
    }

    [Fact]
    public void Create_EmptyInitiatorUserId_ThrowsArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            CandidateOrganisationBlock.Create(
                organisationId: _organisationId,
                candidateProfileId: _candidateProfileId,
                initiatorUserId: Guid.Empty));
        Assert.Equal("initiatorUserId", exception.ParamName);
    }

    [Fact]
    public void Create_WithWhiteSpaceReason_ThrowsArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            CandidateOrganisationBlock.Create(
                organisationId: _organisationId,
                candidateProfileId: _candidateProfileId,
                initiatorUserId: _initiatorUserId,
                reason: "   "));
        Assert.Equal("reason", exception.ParamName);
    }

    [Fact]
    public void Create_ReasonExceedingMaxLength_ThrowsArgumentOutOfRangeException()
    {
        var longReason = new string('x', CandidateOrganisationBlock.MaxReasonLength + 1);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateOrganisationBlock.Create(
                organisationId: _organisationId,
                candidateProfileId: _candidateProfileId,
                initiatorUserId: _initiatorUserId,
                reason: longReason));
        Assert.Equal("reason", exception.ParamName);
    }

    [Fact]
    public void Create_WithInvalidStatus_ThrowsArgumentOutOfRangeException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            CandidateOrganisationBlock.Create(
                organisationId: _organisationId,
                candidateProfileId: _candidateProfileId,
                initiatorUserId: _initiatorUserId,
                status: (CandidateOrganisationBlockStatus)999));
        Assert.Equal("status", exception.ParamName);
    }

    [Fact]
    public void Create_UpperCaseReason_IsTrimmedAndStored()
    {
        var block = CandidateOrganisationBlock.Create(
            organisationId: _organisationId,
            candidateProfileId: _candidateProfileId,
            initiatorUserId: _initiatorUserId,
            reason: "  Trimmed reason  ");

        Assert.Equal("Trimmed reason", block.Reason);
    }

    [Fact]
    public void Activate_AlreadyActive_Throws()
    {
        var block = CandidateOrganisationBlock.Create(
            organisationId: _organisationId,
            candidateProfileId: _candidateProfileId,
            initiatorUserId: _initiatorUserId);

        var exception = Assert.Throws<InvalidOperationException>(() => block.Activate());
        Assert.Contains("Already Active", exception.Message);
    }

    [Fact]
    public void Inactivate_AlreadyInactive_Throws()
    {
        var block = CandidateOrganisationBlock.Create(
            organisationId: _organisationId,
            candidateProfileId: _candidateProfileId,
            initiatorUserId: _initiatorUserId);

        block.Inactivate();

        var exception = Assert.Throws<InvalidOperationException>(() => block.Inactivate());
        Assert.Contains("Already Inactive", exception.Message);
    }

    [Fact]
    public void Inactivate_ValidTransition_SetsInactive()
    {
        var block = CandidateOrganisationBlock.Create(
            organisationId: _organisationId,
            candidateProfileId: _candidateProfileId,
            initiatorUserId: _initiatorUserId);

        block.Inactivate();

        Assert.Equal(CandidateOrganisationBlockStatus.Inactive, block.Status);
        Assert.True(block.UpdatedAt != default);
    }

    [Fact]
    public void Activate_ValidTransition_SetsActive()
    {
        var block = CandidateOrganisationBlock.Create(
            organisationId: _organisationId,
            candidateProfileId: _candidateProfileId,
            initiatorUserId: _initiatorUserId);

        block.Inactivate();
        block.Activate();

        Assert.Equal(CandidateOrganisationBlockStatus.Active, block.Status);
        Assert.True(block.UpdatedAt != default);
    }

    [Fact]
    public void UpdateReason_ValidReason_UpdatesReason()
    {
        var block = CandidateOrganisationBlock.Create(
            organisationId: _organisationId,
            candidateProfileId: _candidateProfileId,
            initiatorUserId: _initiatorUserId,
            reason: "Old reason");

        block.UpdateReason("New reason");

        Assert.Equal("New reason", block.Reason);
        Assert.True(block.UpdatedAt != default);
    }

    [Fact]
    public void UpdateReason_OverflowReason_Throws()
    {
        var block = CandidateOrganisationBlock.Create(
            organisationId: _organisationId,
            candidateProfileId: _candidateProfileId,
            initiatorUserId: _initiatorUserId);

        var longReason = new string('x', CandidateOrganisationBlock.MaxReasonLength + 1);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => block.UpdateReason(longReason));
        Assert.Equal("reason", exception.ParamName);
    }

    [Fact]
    public void Unblock_InactivatesAndUpdatesReason()
    {
        var block = CandidateOrganisationBlock.Create(
            organisationId: _organisationId,
            candidateProfileId: _candidateProfileId,
            initiatorUserId: _initiatorUserId,
            status: CandidateOrganisationBlockStatus.Active,
            reason: "Blocked");

        block.Unblock(reason: "No longer needed");

        Assert.Equal(CandidateOrganisationBlockStatus.Inactive, block.Status);
        Assert.Equal("No longer needed", block.Reason);
        Assert.True(block.UpdatedAt != default);
    }
}
