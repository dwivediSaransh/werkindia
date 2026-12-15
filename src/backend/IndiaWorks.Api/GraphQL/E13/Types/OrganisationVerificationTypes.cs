using System;
using System.Collections.Generic;

namespace IndiaWorks.Api.GraphQL.E13.Types;

public sealed record OrganisationIdentifierEvidence(
    Guid Id,
    string IdentifierType,
    string? MaskedDisplay,
    string VerificationStatus,
    string? VerificationSource,
    DateTime? VerifiedAt,
    DateTime CreatedAt);

public sealed record CommercialFingerprintStatus(
    bool HasFingerprint,
    string? FingerprintHex,
    int VerifiedIdentifierCount);

public sealed record OrganisationVerificationEvidencePayload(
    Guid OrganisationId,
    string LegalName,
    string? TradeName,
    string VerificationStatus,
    CommercialFingerprintStatus CommercialFingerprint,
    IReadOnlyList<OrganisationIdentifierEvidence> Identifiers);

public sealed record ApproveOrganisationVerificationInput(
    Guid OrganisationId,
    string? Reason = null,
    Guid? CallerUserAccountId = null,
    string? CorrelationId = null);

public sealed record RejectOrganisationVerificationInput(
    Guid OrganisationId,
    string Reason = "",
    Guid? CallerUserAccountId = null,
    string? CorrelationId = null);

public sealed record OrganisationVerificationDecisionPayload
{
    public bool Success { get; init; }
    public Guid OrganisationId { get; init; }
    public string? Status { get; init; }
    public string? Reason { get; init; }
    public CommercialFingerprintStatus? CommercialFingerprint { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }
}
