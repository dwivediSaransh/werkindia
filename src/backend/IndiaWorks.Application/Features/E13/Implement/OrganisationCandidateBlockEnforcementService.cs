using System;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E13.Implement;
using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E13;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E13.Implement;

/// <summary>
/// Implements the block/unblock enforcement service (IW8-245): the central rule
/// consumed by job feed, alerts, contact, candidate search and reveal.
///
/// The boundary is the CandidateOrganisationBlock entity created by IW8-244:
/// one row per (OrganisationId, CandidateProfileId), status Active/Inactive.
/// An active block denies the organisation access to the candidate profile.
///
/// Behaviour:
/// - ExecuteAsync applies or removes a candidate organisation block for an
///   authorised organisation admin. It validates input, authorizes the actor,
///   enforces the domain invariant (unique active block per pair, reason length,
///   valid status transitions) and persists state transactionally.
/// - GetBlockStateAsync is the central read rule; consumers (job feed, alerts,
///   contact, candidate search, reveal) call it and deny access when the status
///   is Active.
///
/// Stable error/result codes where exposed: VALIDATION_FAILED, FORBIDDEN,
/// ROLE_NOT_ALLOWED, ACTION_NOT_ALLOWED.
/// </summary>
public sealed class OrganisationCandidateBlockEnforcementService(
    ICandidateOrganisationBlockRepository blockRepository,
    IOrganisationMembershipRepository membershipRepository,
    ILogger<OrganisationCandidateBlockEnforcementService> logger)
{
    public async Task<OrganisationCandidateBlockActionResult> ExecuteAsync(
        OrganisationCandidateBlockRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate request fields
        if (request.CallerUserAccountId == Guid.Empty)
        {
            logger.LogWarning("Block rejected: CallerUserAccountId is empty.");
            return OrganisationCandidateBlockActionResult.Fail(
                OrganisationCandidateBlockErrorCodes.ValidationFailed,
                "CallerUserAccountId must not be empty.");
        }

        if (request.OrganisationId == Guid.Empty)
        {
            logger.LogWarning("Block rejected: OrganisationId is empty.");
            return OrganisationCandidateBlockActionResult.Fail(
                OrganisationCandidateBlockErrorCodes.ValidationFailed,
                "OrganisationId must not be empty.");
        }

        if (request.CandidateProfileId == Guid.Empty)
        {
            logger.LogWarning("Block rejected: CandidateProfileId is empty.");
            return OrganisationCandidateBlockActionResult.Fail(
                OrganisationCandidateBlockErrorCodes.ValidationFailed,
                "CandidateProfileId must not be empty.");
        }

        // Reason is optional; domain invariants apply when supplied.
        if (request.Reason is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(request.Reason);
            if (request.Reason.Length > CandidateOrganisationBlock.MaxReasonLength)
            {
                logger.LogWarning(
                    "Block rejected: Reason exceeds {Max} characters.",
                    CandidateOrganisationBlock.MaxReasonLength);
                return OrganisationCandidateBlockActionResult.Fail(
                    OrganisationCandidateBlockErrorCodes.ValidationFailed,
                    $"Reason cannot exceed {CandidateOrganisationBlock.MaxReasonLength} characters.");
            }
        }

        // 2. Authorize: caller must be an active organisation member with a
        //    trust/moderation role. Auth transport belongs to the consuming layer.
        if (membershipRepository is null)
        {
            throw new InvalidOperationException("IOrganisationMembershipRepository is not registered.");
        }
        var membership = await membershipRepository.GetAsync(
            request.OrganisationId, request.CallerUserAccountId, cancellationToken);

        if (membership is null || membership.Status != MembershipStatus.Active)
        {
            logger.LogWarning(
                "Block rejected: active organisation membership required for org {OrgId} by user {UserId}",
                request.OrganisationId,
                MaskGuid(request.CallerUserAccountId));
            return OrganisationCandidateBlockActionResult.Fail(
                OrganisationCandidateBlockErrorCodes.Forbidden,
                "Active organisation membership is required.");
        }

        if (!membership.CanManageTeam())
        {
            logger.LogWarning(
                "Block rejected: caller {UserId} lacks a trust role in org {OrgId}",
                MaskGuid(request.CallerUserAccountId),
                request.OrganisationId);
            return OrganisationCandidateBlockActionResult.Fail(
                OrganisationCandidateBlockErrorCodes.RoleNotAllowed,
                "Caller does not have permission to manage candidate blocks.");
        }

        // 3. Enforce the block/unblock action.
        CandidateOrganisationBlock? existingBlock = null;

        if (request.Action == OrganisationCandidateBlockAction.Block)
        {
            existingBlock = await blockRepository.GetByOrganisationAndCandidateAsync(
                request.OrganisationId, request.CandidateProfileId, cancellationToken);

            if (existingBlock is not null && existingBlock.Status == CandidateOrganisationBlockStatus.Active)
            {
                logger.LogWarning(
                    "Block rejected: candidate {CandidateProfileId} is already blocked by org {OrganisationId}",
                    request.CandidateProfileId,
                    request.OrganisationId);
                return OrganisationCandidateBlockActionResult.Fail(
                    OrganisationCandidateBlockErrorCodes.ActionNotAllowed,
                    "Candidate is already blocked by this organisation.",
                    status: CandidateOrganisationBlockStatus.Active);
            }

            if (existingBlock is null)
            {
                existingBlock = CandidateOrganisationBlock.Create(
                    organisationId: request.OrganisationId,
                    candidateProfileId: request.CandidateProfileId,
                    initiatorUserId: request.CallerUserAccountId,
                    reason: request.Reason);
                await blockRepository.AddAsync(existingBlock, cancellationToken);
            }
            else
            {
                existingBlock.Activate();
                if (!string.IsNullOrWhiteSpace(request.Reason))
                {
                    existingBlock.UpdateReason(request.Reason);
                }
            }
        }
        else
        {
            existingBlock = await blockRepository.GetByOrganisationAndCandidateAsync(
                request.OrganisationId, request.CandidateProfileId, cancellationToken);

            if (existingBlock is null || existingBlock.Status != CandidateOrganisationBlockStatus.Active)
            {
                logger.LogWarning(
                    "Block rejected: candidate {CandidateProfileId} is not blocked by org {OrganisationId}",
                    request.CandidateProfileId,
                    request.OrganisationId);
                return OrganisationCandidateBlockActionResult.Fail(
                    OrganisationCandidateBlockErrorCodes.ActionNotAllowed,
                    "Candidate is not currently blocked by this organisation.");
            }

            existingBlock.Unblock(request.Reason);
        }

        // 4. Persist state transactionally.
        await blockRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "CandidateOrganisationBlock {BlockId} {Action} for candidate {CandidateProfileId} by organisation {OrganisationId}",
            existingBlock!.Id,
            request.Action,
            request.CandidateProfileId,
            request.OrganisationId);

        return OrganisationCandidateBlockActionResult.Ok(
            organisationId: request.OrganisationId,
            candidateProfileId: request.CandidateProfileId,
            status: existingBlock!.Status);
    }

    /// <summary>
    /// Central block enforcement rule (AC1). Returns the current status of the
    /// candidate/organisation boundary. Consumers deny access when the status is
    /// <see cref="CandidateOrganisationBlockStatus.Active"/>.
    /// </summary>
    public async Task<OrganisationCandidateBlockActionResult> GetBlockStateAsync(
        Guid organisationId,
        Guid candidateProfileId,
        CancellationToken cancellationToken = default)
    {
        if (organisationId == Guid.Empty)
        {
            logger.LogWarning("GetBlockState rejected: OrganisationId is empty.");
            return OrganisationCandidateBlockActionResult.Fail(
                OrganisationCandidateBlockErrorCodes.ValidationFailed,
                "OrganisationId must not be empty.");
        }

        if (candidateProfileId == Guid.Empty)
        {
            logger.LogWarning("GetBlockState rejected: CandidateProfileId is empty.");
            return OrganisationCandidateBlockActionResult.Fail(
                OrganisationCandidateBlockErrorCodes.ValidationFailed,
                "CandidateProfileId must not be empty.");
        }

        var block = await blockRepository.GetByOrganisationAndCandidateAsync(
            organisationId, candidateProfileId, cancellationToken);

        return OrganisationCandidateBlockActionResult.Ok(
            organisationId: organisationId,
            candidateProfileId: candidateProfileId,
            status: block?.Status ?? CandidateOrganisationBlockStatus.Inactive);
    }

    /// <summary>
    /// Masks a GUID in log output so identifiers are not written as raw values.
    /// </summary>
    private static string MaskGuid(Guid guid) =>
        guid.ToString("N")[..8];
}
