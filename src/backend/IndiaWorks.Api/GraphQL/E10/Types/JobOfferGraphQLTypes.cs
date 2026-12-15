using System;
using HotChocolate;

namespace IndiaWorks.Api.GraphQL.E10.Types;

[GraphQLName("JobOffer")]
public sealed record CandidateJobOfferType(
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
    DateTime? UpdatedAt
);

public sealed record CreateJobOfferInput(
    Guid OrganisationId,
    Guid ApplicationId,
    string? OfferedCompensationJson = null,
    DateOnly? ProposedStartDate = null,
    DateTime? ExpiresAt = null,
    string? Notes = null,
    string Status = "DRAFT"
);

public sealed record SendJobOfferInput(
    Guid OrganisationId,
    Guid OfferId,
    DateTime? ExpiresAt = null
);

public sealed record WithdrawJobOfferInput(
    Guid OrganisationId,
    Guid OfferId,
    string? Reason = null
);

public sealed record AcceptJobOfferInput(
    Guid OrganisationId,
    Guid OfferId,
    string? Notes = null
);

public sealed record DeclineJobOfferInput(
    Guid OrganisationId,
    Guid OfferId,
    string? Reason = null
);

public sealed record UpdateJobOfferTermsInput(
    Guid OrganisationId,
    Guid OfferId,
    DateOnly? ProposedStartDate = null,
    DateTime? ExpiresAt = null,
    string? OfferedCompensationJson = null,
    string? Notes = null
);
