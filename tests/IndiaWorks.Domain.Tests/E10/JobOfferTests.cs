using System;
using IndiaWorks.Domain.E10;
using Xunit;

namespace IndiaWorks.Domain.Tests.E10;

public sealed class JobOfferTests
{
    private readonly Guid _validAppId = Guid.NewGuid();
    private readonly Guid _validOrgId = Guid.NewGuid();
    private readonly Guid _validUserId = Guid.NewGuid();
    private const string ValidJson = "{\"base\":600000,\"bonus\":50000,\"currency\":\"INR\"}";

    [Fact]
    public void Create_WithValidParameters_SetsPropertiesCorrectly()
    {
        var startDate = new DateOnly(2026, 12, 1);
        var expiresAt = DateTime.UtcNow.AddDays(7);

        var offer = JobOffer.Create(
            candidateApplicationId: _validAppId,
            organisationId: _validOrgId,
            createdByUserAccountId: _validUserId,
            offeredCompensationJson: ValidJson,
            proposedStartDate: startDate,
            expiresAt: expiresAt,
            notes: "Subject to background verification",
            status: OfferStatus.Draft);

        Assert.NotEqual(Guid.Empty, offer.Id);
        Assert.Equal(_validAppId, offer.CandidateApplicationId);
        Assert.Equal(_validOrgId, offer.OrganisationId);
        Assert.Equal(_validUserId, offer.CreatedByUserAccountId);
        Assert.Equal(OfferStatus.Draft, offer.Status);
        Assert.Equal(ValidJson, offer.OfferedCompensationJson);
        Assert.Equal(startDate, offer.ProposedStartDate);
        Assert.Equal(expiresAt, offer.ExpiresAt);
        Assert.Equal("Subject to background verification", offer.Notes);
        Assert.Null(offer.SentAt);
        Assert.Null(offer.RespondedAt);
        Assert.NotEqual(default, offer.CreatedAt);
        Assert.Null(offer.UpdatedAt);
    }

    [Fact]
    public void Create_WithInvalidCompensationJson_ThrowsArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            JobOffer.Create(
                _validAppId,
                _validOrgId,
                _validUserId,
                offeredCompensationJson: "INVALID_NOT_JSON"));

        Assert.Contains("valid JSON", ex.Message);
    }

    [Fact]
    public void Create_WithEmptyGuids_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            JobOffer.Create(Guid.Empty, _validOrgId, _validUserId));
        Assert.Throws<ArgumentException>(() =>
            JobOffer.Create(_validAppId, Guid.Empty, _validUserId));
        Assert.Throws<ArgumentException>(() =>
            JobOffer.Create(_validAppId, _validOrgId, Guid.Empty));
    }

    [Fact]
    public void Send_TransitionsStatusToSent()
    {
        var offer = JobOffer.Create(_validAppId, _validOrgId, _validUserId, ValidJson);
        var expiry = DateTime.UtcNow.AddDays(5);

        offer.Send(expiresAt: expiry);

        Assert.Equal(OfferStatus.Sent, offer.Status);
        Assert.NotNull(offer.SentAt);
        Assert.Equal(expiry, offer.ExpiresAt);
        Assert.NotNull(offer.UpdatedAt);
    }

    [Fact]
    public void Accept_TransitionsStatusToAccepted()
    {
        var offer = JobOffer.Create(_validAppId, _validOrgId, _validUserId, ValidJson);
        offer.Send();

        offer.Accept(notes: "Accepted via email");

        Assert.Equal(OfferStatus.Accepted, offer.Status);
        Assert.NotNull(offer.RespondedAt);
        Assert.Contains("Accepted via email", offer.Notes);
        Assert.NotNull(offer.UpdatedAt);
    }

    [Fact]
    public void Decline_TransitionsStatusToDeclined()
    {
        var offer = JobOffer.Create(_validAppId, _validOrgId, _validUserId, ValidJson);
        offer.Send();

        offer.Decline(reason: "Accepted another role");

        Assert.Equal(OfferStatus.Declined, offer.Status);
        Assert.NotNull(offer.RespondedAt);
        Assert.Contains("Accepted another role", offer.Notes);
    }

    [Fact]
    public void Withdraw_TransitionsStatusToWithdrawn()
    {
        var offer = JobOffer.Create(_validAppId, _validOrgId, _validUserId, ValidJson);
        offer.Send();

        offer.Withdraw(reason: "Position put on hold");

        Assert.Equal(OfferStatus.Withdrawn, offer.Status);
        Assert.Contains("Position put on hold", offer.Notes);
    }

    [Fact]
    public void Expire_TransitionsStatusToExpired()
    {
        var offer = JobOffer.Create(_validAppId, _validOrgId, _validUserId, ValidJson);
        offer.Send();

        offer.Expire();

        Assert.Equal(OfferStatus.Expired, offer.Status);
    }

    [Fact]
    public void Accept_WhenAlreadyDeclined_ThrowsInvalidOperationException()
    {
        var offer = JobOffer.Create(_validAppId, _validOrgId, _validUserId, ValidJson);
        offer.Send();
        offer.Decline();

        Assert.Throws<InvalidOperationException>(() => offer.Accept());
    }

    [Fact]
    public void UpdateTerms_InDraft_UpdatesPropertiesSuccessfully()
    {
        var offer = JobOffer.Create(_validAppId, _validOrgId, _validUserId, ValidJson);
        var newStartDate = new DateOnly(2027, 1, 1);
        const string updatedJson = "{\"base\":700000,\"bonus\":80000,\"currency\":\"INR\"}";

        offer.UpdateTerms(newStartDate, DateTime.UtcNow.AddDays(14), updatedJson, "Revised salary");

        Assert.Equal(newStartDate, offer.ProposedStartDate);
        Assert.Equal(updatedJson, offer.OfferedCompensationJson);
        Assert.Equal("Revised salary", offer.Notes);
    }

    [Fact]
    public void UpdateTerms_WhenAccepted_ThrowsInvalidOperationException()
    {
        var offer = JobOffer.Create(_validAppId, _validOrgId, _validUserId, ValidJson);
        offer.Send();
        offer.Accept();

        Assert.Throws<InvalidOperationException>(() =>
            offer.UpdateTerms(null, null, null));
    }
}
