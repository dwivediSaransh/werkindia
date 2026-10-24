using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E13.Create;
using IndiaWorks.Domain.E02;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E13.Verification;

/// <summary>
/// Admin operations service for reviewing organisation verification evidence,
/// approving or rejecting verification status, and viewing commercial fingerprint status (IW8-251).
/// Enforces ADMIN persona authorization and audit logging per IW8-248.
/// </summary>
public sealed class OrganisationVerificationAdminService
{
    private readonly IOrganisationRepository _organisationRepository;
    private readonly IAdminAuthorizationPolicy _adminPolicy;
    private readonly IAdminAuditStore _auditStore;
    private readonly ILogger<OrganisationVerificationAdminService> _logger;

    public OrganisationVerificationAdminService(
        IOrganisationRepository organisationRepository,
        IAdminAuthorizationPolicy adminPolicy,
        IAdminAuditStore auditStore,
        ILogger<OrganisationVerificationAdminService> logger)
    {
        _organisationRepository = organisationRepository ?? throw new ArgumentNullException(nameof(organisationRepository));
        _adminPolicy = adminPolicy ?? throw new ArgumentNullException(nameof(adminPolicy));
        _auditStore = auditStore ?? throw new ArgumentNullException(nameof(auditStore));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Gets verification evidence metadata, identifier details, and commercial identity fingerprint status.
    /// </summary>
    public async Task<OrganisationVerificationEvidenceResult> GetVerificationEvidenceAsync(
        Guid organisationId,
        Guid? callerUserAccountId = null,
        CancellationToken ct = default)
    {
        if (organisationId == Guid.Empty)
        {
            _logger.LogWarning("GetVerificationEvidence rejected: OrganisationId is empty.");
            return OrganisationVerificationEvidenceResult.Fail(
                OrganisationVerificationErrorCodes.ValidationFailed,
                "OrganisationId must not be empty.");
        }

        if (callerUserAccountId.HasValue && callerUserAccountId.Value != Guid.Empty)
        {
            var auth = await _adminPolicy.AuthorizeAsync(
                new AdminAuthorizationContext(callerUserAccountId.Value, organisationId, null),
                ct);

            if (!auth.IsAuthorized)
            {
                _logger.LogWarning(
                    "GetVerificationEvidence denied for org {OrganisationId} by user {CallerId}: {ErrorCode}",
                    MaskGuid(organisationId),
                    MaskUserId(callerUserAccountId.Value),
                    auth.ErrorCode);

                return OrganisationVerificationEvidenceResult.Fail(
                    auth.ErrorCode ?? OrganisationVerificationErrorCodes.Forbidden,
                    auth.Reason ?? "Caller is not authorized to review verification evidence.");
            }
        }

        var organisation = await _organisationRepository.GetByIdAsync(organisationId, ct);
        if (organisation is null)
        {
            _logger.LogWarning("GetVerificationEvidence rejected: organisation {OrganisationId} not found.", MaskGuid(organisationId));
            return OrganisationVerificationEvidenceResult.Fail(
                OrganisationVerificationErrorCodes.OrganisationNotFound,
                $"Organisation '{organisationId}' was not found.");
        }

        var hasFingerprint = organisation.CommercialIdentityFingerprint != null && organisation.CommercialIdentityFingerprint.Length > 0;
        var fingerprintHex = hasFingerprint ? Convert.ToHexString(organisation.CommercialIdentityFingerprint!) : null;
        var verifiedCount = organisation.Identifiers.Count(i => i.VerificationStatus == VerificationStatus.Verified);

        var commercialFingerprint = new CommercialFingerprintStatusDto(
            HasFingerprint: hasFingerprint,
            FingerprintHex: fingerprintHex,
            VerifiedIdentifierCount: verifiedCount);

        var identifierDtos = organisation.Identifiers.Select(i => new OrganisationIdentifierEvidenceDto(
            Id: i.Id,
            IdentifierType: i.IdentifierType.ToString(),
            MaskedDisplay: i.MaskedDisplay,
            VerificationStatus: i.VerificationStatus.ToString(),
            VerificationSource: i.VerificationSource,
            VerifiedAt: i.VerifiedAt,
            CreatedAt: i.CreatedAt)).ToList();

        return OrganisationVerificationEvidenceResult.Ok(
            organisationId: organisation.Id,
            legalName: organisation.LegalName,
            tradeName: organisation.TradeName,
            verificationStatus: organisation.VerificationStatus.ToString(),
            commercialFingerprint: commercialFingerprint,
            identifiers: identifierDtos);
    }

    /// <summary>
    /// Approves organisation verification, recomputes commercial identity fingerprint, and audits the admin action.
    /// </summary>
    public async Task<OrganisationVerificationDecisionResult> ApproveAsync(
        ApproveOrganisationVerificationInput input,
        CancellationToken ct = default)
    {
        if (input.OrganisationId == Guid.Empty)
        {
            _logger.LogWarning("Approve rejected: OrganisationId is empty.");
            return OrganisationVerificationDecisionResult.Fail(
                OrganisationVerificationErrorCodes.ValidationFailed,
                "OrganisationId must not be empty.");
        }

        if (!input.CallerUserAccountId.HasValue || input.CallerUserAccountId.Value == Guid.Empty)
        {
            _logger.LogWarning("Approve rejected: CallerUserAccountId is empty.");
            return OrganisationVerificationDecisionResult.Fail(
                OrganisationVerificationErrorCodes.ValidationFailed,
                "CallerUserAccountId must not be empty.");
        }

        var auth = await _adminPolicy.AuthorizeAsync(
            new AdminAuthorizationContext(input.CallerUserAccountId.Value, input.OrganisationId, input.CorrelationId),
            ct);

        if (!auth.IsAuthorized)
        {
            _logger.LogWarning(
                "Approve denied for organisation {OrganisationId} by caller {CallerId}: {ErrorCode} {Reason}",
                MaskGuid(input.OrganisationId),
                MaskUserId(input.CallerUserAccountId.Value),
                auth.ErrorCode,
                auth.Reason);

            await _auditStore.RecordAsync(
                AdminAuditRecord.FailAttempt(
                    action: "ApproveOrganisationVerification",
                    actorUserAccountId: input.CallerUserAccountId.Value,
                    organisationId: input.OrganisationId,
                    reason: input.Reason,
                    correlationId: input.CorrelationId,
                    outcome: "Failure",
                    errorCode: auth.ErrorCode,
                    errorMessage: auth.Reason),
                ct);

            return OrganisationVerificationDecisionResult.Fail(
                auth.ErrorCode ?? OrganisationVerificationErrorCodes.Forbidden,
                auth.Reason ?? "Caller is not authorized to approve organisation verification.");
        }

        var organisation = await _organisationRepository.GetByIdAsync(input.OrganisationId, ct);
        if (organisation is null)
        {
            _logger.LogWarning("Approve rejected: organisation {OrganisationId} not found.", MaskGuid(input.OrganisationId));
            return OrganisationVerificationDecisionResult.Fail(
                OrganisationVerificationErrorCodes.OrganisationNotFound,
                $"Organisation '{input.OrganisationId}' was not found.");
        }

        organisation.UpdateVerificationStatus(VerificationStatus.Verified);
        foreach (var id in organisation.Identifiers)
        {
            if (id.VerificationStatus != VerificationStatus.Verified)
            {
                id.MarkVerified(input.Reason ?? "Admin verification approved");
            }
        }
        organisation.RecomputeCommercialIdentityFingerprint();

        await _organisationRepository.SaveChangesAsync(ct);

        await _auditStore.RecordAsync(
            AdminAuditRecord.SuccessAttempt(
                action: "ApproveOrganisationVerification",
                actorUserAccountId: input.CallerUserAccountId.Value,
                organisationId: input.OrganisationId,
                reason: input.Reason,
                correlationId: input.CorrelationId),
            ct);

        _logger.LogInformation(
            "Admin approved organisation verification for {OrganisationId} by {CallerId}. Fingerprint: {HasFingerprint}",
            MaskGuid(input.OrganisationId),
            MaskUserId(input.CallerUserAccountId.Value),
            organisation.CommercialIdentityFingerprint != null);

        var hasFingerprint = organisation.CommercialIdentityFingerprint != null && organisation.CommercialIdentityFingerprint.Length > 0;
        var fingerprintHex = hasFingerprint ? Convert.ToHexString(organisation.CommercialIdentityFingerprint!) : null;
        var verifiedCount = organisation.Identifiers.Count(i => i.VerificationStatus == VerificationStatus.Verified);

        return OrganisationVerificationDecisionResult.Ok(
            organisationId: organisation.Id,
            status: organisation.VerificationStatus.ToString(),
            reason: input.Reason,
            commercialFingerprint: new CommercialFingerprintStatusDto(hasFingerprint, fingerprintHex, verifiedCount));
    }

    /// <summary>
    /// Rejects organisation verification with a required reason, and audits the admin action.
    /// </summary>
    public async Task<OrganisationVerificationDecisionResult> RejectAsync(
        RejectOrganisationVerificationInput input,
        CancellationToken ct = default)
    {
        if (input.OrganisationId == Guid.Empty)
        {
            _logger.LogWarning("Reject rejected: OrganisationId is empty.");
            return OrganisationVerificationDecisionResult.Fail(
                OrganisationVerificationErrorCodes.ValidationFailed,
                "OrganisationId must not be empty.");
        }

        if (!input.CallerUserAccountId.HasValue || input.CallerUserAccountId.Value == Guid.Empty)
        {
            _logger.LogWarning("Reject rejected: CallerUserAccountId is empty.");
            return OrganisationVerificationDecisionResult.Fail(
                OrganisationVerificationErrorCodes.ValidationFailed,
                "CallerUserAccountId must not be empty.");
        }

        if (string.IsNullOrWhiteSpace(input.Reason))
        {
            _logger.LogWarning("Reject rejected: Reason is required.");
            return OrganisationVerificationDecisionResult.Fail(
                OrganisationVerificationErrorCodes.ValidationFailed,
                "Reason is required when rejecting organisation verification.");
        }

        var auth = await _adminPolicy.AuthorizeAsync(
            new AdminAuthorizationContext(input.CallerUserAccountId.Value, input.OrganisationId, input.CorrelationId),
            ct);

        if (!auth.IsAuthorized)
        {
            _logger.LogWarning(
                "Reject denied for organisation {OrganisationId} by caller {CallerId}: {ErrorCode} {Reason}",
                MaskGuid(input.OrganisationId),
                MaskUserId(input.CallerUserAccountId.Value),
                auth.ErrorCode,
                auth.Reason);

            await _auditStore.RecordAsync(
                AdminAuditRecord.FailAttempt(
                    action: "RejectOrganisationVerification",
                    actorUserAccountId: input.CallerUserAccountId.Value,
                    organisationId: input.OrganisationId,
                    reason: input.Reason,
                    correlationId: input.CorrelationId,
                    outcome: "Failure",
                    errorCode: auth.ErrorCode,
                    errorMessage: auth.Reason),
                ct);

            return OrganisationVerificationDecisionResult.Fail(
                auth.ErrorCode ?? OrganisationVerificationErrorCodes.Forbidden,
                auth.Reason ?? "Caller is not authorized to reject organisation verification.");
        }

        var organisation = await _organisationRepository.GetByIdAsync(input.OrganisationId, ct);
        if (organisation is null)
        {
            _logger.LogWarning("Reject rejected: organisation {OrganisationId} not found.", MaskGuid(input.OrganisationId));
            return OrganisationVerificationDecisionResult.Fail(
                OrganisationVerificationErrorCodes.OrganisationNotFound,
                $"Organisation '{input.OrganisationId}' was not found.");
        }

        organisation.UpdateVerificationStatus(VerificationStatus.Rejected);
        foreach (var id in organisation.Identifiers)
        {
            if (id.VerificationStatus != VerificationStatus.Verified)
            {
                id.MarkRejected(input.Reason);
            }
        }
        organisation.RecomputeCommercialIdentityFingerprint();

        await _organisationRepository.SaveChangesAsync(ct);

        await _auditStore.RecordAsync(
            AdminAuditRecord.SuccessAttempt(
                action: "RejectOrganisationVerification",
                actorUserAccountId: input.CallerUserAccountId.Value,
                organisationId: input.OrganisationId,
                reason: input.Reason,
                correlationId: input.CorrelationId),
            ct);

        _logger.LogInformation(
            "Admin rejected organisation verification for {OrganisationId} by {CallerId}.",
            MaskGuid(input.OrganisationId),
            MaskUserId(input.CallerUserAccountId.Value));

        var hasFingerprint = organisation.CommercialIdentityFingerprint != null && organisation.CommercialIdentityFingerprint.Length > 0;
        var fingerprintHex = hasFingerprint ? Convert.ToHexString(organisation.CommercialIdentityFingerprint!) : null;
        var verifiedCount = organisation.Identifiers.Count(i => i.VerificationStatus == VerificationStatus.Verified);

        return OrganisationVerificationDecisionResult.Ok(
            organisationId: organisation.Id,
            status: organisation.VerificationStatus.ToString(),
            reason: input.Reason,
            commercialFingerprint: new CommercialFingerprintStatusDto(hasFingerprint, fingerprintHex, verifiedCount));
    }

    private static string MaskGuid(Guid guid) =>
        guid.ToString("N")[..8];

    private static string MaskUserId(Guid userId) =>
        userId.ToString("N")[..8] + "…";
}
