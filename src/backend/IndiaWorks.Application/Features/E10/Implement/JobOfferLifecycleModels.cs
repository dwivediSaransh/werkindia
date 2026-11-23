using System;
using System.Collections.Generic;
using IndiaWorks.Domain.E10;

namespace IndiaWorks.Application.Features.E10.Implement;

public static class JobOfferErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Forbidden = "FORBIDDEN";
    public const string NotFound = "NOT_FOUND";
    public const string Conflict = "CONFLICT";
}

public sealed record CreateJobOfferRequest(
    Guid OrganisationId,
    Guid ApplicationId,
    Guid CreatedByUserAccountId,
    string? OfferedCompensationJson = null,
    DateOnly? ProposedStartDate = null,
    DateTime? ExpiresAt = null,
    string? Notes = null,
    string Status = OfferStatus.Draft);

public sealed record SendJobOfferRequest(
    Guid OrganisationId,
    Guid OfferId,
    Guid CallerUserId,
    DateTime? ExpiresAt = null);

public sealed record AcceptJobOfferRequest(
    Guid OrganisationId,
    Guid OfferId,
    Guid CallerUserId,
    DateTime? RespondedAt = null,
    string? Notes = null);

public sealed record DeclineJobOfferRequest(
    Guid OrganisationId,
    Guid OfferId,
    Guid CallerUserId,
    string? Reason = null,
    DateTime? RespondedAt = null);

public sealed record WithdrawJobOfferRequest(
    Guid OrganisationId,
    Guid OfferId,
    Guid CallerUserId,
    string? Reason = null,
    DateTime? WithdrawnAt = null);

public sealed record UpdateJobOfferTermsRequest(
    Guid OrganisationId,
    Guid OfferId,
    Guid CallerUserId,
    DateOnly? ProposedStartDate = null,
    DateTime? ExpiresAt = null,
    string? OfferedCompensationJson = null,
    string? Notes = null);

public sealed record JobOfferDto(
    Guid Id,
    Guid ApplicationId,
    Guid OrganisationId,
    Guid CreatedByUserAccountId,
    string Status,
    string? OfferedCompensationJson,
    DateOnly? ProposedStartDate,
    DateTime? ExpiresAt,
    DateTime? SentAt,
    DateTime? RespondedAt,
    string? Notes,
    DateTime CreatedAt,
    DateTime? UpdatedAt)
{
    public static JobOfferDto FromDomain(JobOffer offer) =>
        new(
            offer.Id,
            offer.CandidateApplicationId,
            offer.OrganisationId,
            offer.CreatedByUserAccountId,
            offer.Status,
            offer.OfferedCompensationJson,
            offer.ProposedStartDate,
            offer.ExpiresAt,
            offer.SentAt,
            offer.RespondedAt,
            offer.Notes,
            offer.CreatedAt,
            offer.UpdatedAt);
}

public sealed record JobOfferResult(
    bool Success,
    string? ErrorCode,
    string? ErrorMessage,
    JobOfferDto? Offer)
{
    public static JobOfferResult Ok(JobOfferDto offer) =>
        new(true, null, null, offer);

    public static JobOfferResult Fail(string errorCode, string errorMessage) =>
        new(false, errorCode, errorMessage, null);
}

public sealed record JobOfferListResult(
    bool Success,
    string? ErrorCode,
    string? ErrorMessage,
    IReadOnlyList<JobOfferDto> Offers)
{
    public static JobOfferListResult Ok(IReadOnlyList<JobOfferDto> offers) =>
        new(true, null, null, offers);

    public static JobOfferListResult Fail(string errorCode, string errorMessage) =>
        new(false, errorCode, errorMessage, Array.Empty<JobOfferDto>());
}
