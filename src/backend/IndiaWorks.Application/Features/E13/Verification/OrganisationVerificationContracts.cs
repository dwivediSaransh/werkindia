using System;
using System.Collections.Generic;

namespace IndiaWorks.Application.Features.E13.Verification;

public sealed record OrganisationIdentifierEvidenceDto(
    Guid Id,
    string IdentifierType,
    string? MaskedDisplay,
    string VerificationStatus,
    string? VerificationSource,
    DateTime? VerifiedAt,
    DateTime CreatedAt);

public sealed record CommercialFingerprintStatusDto(
    bool HasFingerprint,
    string? FingerprintHex,
    int VerifiedIdentifierCount);

public sealed record OrganisationVerificationEvidenceResult
{
    public bool Success { get; init; }
    public Guid OrganisationId { get; init; }
    public string LegalName { get; init; } = string.Empty;
    public string? TradeName { get; init; }
    public string VerificationStatus { get; init; } = string.Empty;
    public CommercialFingerprintStatusDto CommercialFingerprint { get; init; } = new(false, null, 0);
    public IReadOnlyList<OrganisationIdentifierEvidenceDto> Identifiers { get; init; } = Array.Empty<OrganisationIdentifierEvidenceDto>();
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }

    public static OrganisationVerificationEvidenceResult Fail(string errorCode, string errorMessage) =>
        new()
        {
            Success = false,
            ErrorCode = errorCode,
            ErrorMessage = errorMessage
        };

    public static OrganisationVerificationEvidenceResult Ok(
        Guid organisationId,
        string legalName,
        string? tradeName,
        string verificationStatus,
        CommercialFingerprintStatusDto commercialFingerprint,
        IReadOnlyList<OrganisationIdentifierEvidenceDto> identifiers) =>
        new()
        {
            Success = true,
            OrganisationId = organisationId,
            LegalName = legalName,
            TradeName = tradeName,
            VerificationStatus = verificationStatus,
            CommercialFingerprint = commercialFingerprint,
            Identifiers = identifiers
        };
}

public sealed record ApproveOrganisationVerificationInput(
    Guid OrganisationId,
    Guid? CallerUserAccountId = null,
    string? Reason = null,
    string? CorrelationId = null);

public sealed record RejectOrganisationVerificationInput(
    Guid OrganisationId,
    Guid? CallerUserAccountId = null,
    string? Reason = null,
    string? CorrelationId = null);

public sealed record OrganisationVerificationDecisionResult
{
    public bool Success { get; init; }
    public Guid OrganisationId { get; init; }
    public string? Status { get; init; }
    public string? Reason { get; init; }
    public CommercialFingerprintStatusDto? CommercialFingerprint { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }

    public static OrganisationVerificationDecisionResult Fail(string errorCode, string errorMessage) =>
        new()
        {
            Success = false,
            ErrorCode = errorCode,
            ErrorMessage = errorMessage
        };

    public static OrganisationVerificationDecisionResult Ok(
        Guid organisationId,
        string status,
        string? reason,
        CommercialFingerprintStatusDto? commercialFingerprint) =>
        new()
        {
            Success = true,
            OrganisationId = organisationId,
            Status = status,
            Reason = reason,
            CommercialFingerprint = commercialFingerprint
        };
}
