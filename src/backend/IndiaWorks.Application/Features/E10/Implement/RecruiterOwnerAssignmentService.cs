using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E10;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E10.Implement;

public sealed class RecruiterOwnerAssignmentService : IRecruiterOwnerAssignmentService
{
    private readonly IRecruiterOwnerAssignmentRepository _repository;
    private readonly ILogger<RecruiterOwnerAssignmentService> _logger;

    public RecruiterOwnerAssignmentService(
        IRecruiterOwnerAssignmentRepository repository,
        ILogger<RecruiterOwnerAssignmentService> logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<RecruiterOwnerAssignmentResult> AssignOwnerAsync(
        AssignRecruiterOwnerRequest request,
        CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.OrganisationId == Guid.Empty)
        {
            return RecruiterOwnerAssignmentResult.Fail(
                RecruiterOwnerErrorCodes.ValidationFailed,
                "OrganisationId cannot be empty.");
        }

        if (request.CandidateProfileId == Guid.Empty)
        {
            return RecruiterOwnerAssignmentResult.Fail(
                RecruiterOwnerErrorCodes.ValidationFailed,
                "CandidateProfileId cannot be empty.");
        }

        // Caller authorization check
        if (request.CallerUserId.HasValue && request.CallerUserId.Value != Guid.Empty)
        {
            var callerMembership = await _repository.GetMembershipAsync(
                request.OrganisationId,
                request.CallerUserId.Value,
                ct);

            if (callerMembership == null || !callerMembership.CanManageJobs())
            {
                _logger.LogWarning(
                    "Forbidden: Caller {CallerUserId} lacks permission to assign recruiter owner in organisation {OrganisationId}.",
                    request.CallerUserId.Value,
                    request.OrganisationId);

                return RecruiterOwnerAssignmentResult.Fail(
                    RecruiterOwnerErrorCodes.Forbidden,
                    "Caller lacks permission to manage recruiter ownership in this organisation.");
            }
        }

        // Validate target owner if specified
        if (request.OwnerUserAccountId.HasValue && request.OwnerUserAccountId.Value != Guid.Empty)
        {
            var targetMembership = await _repository.GetMembershipAsync(
                request.OrganisationId,
                request.OwnerUserAccountId.Value,
                ct);

            if (targetMembership == null)
            {
                _logger.LogWarning(
                    "Target owner {TargetOwnerId} is not a member of organisation {OrganisationId}.",
                    request.OwnerUserAccountId.Value,
                    request.OrganisationId);

                return RecruiterOwnerAssignmentResult.Fail(
                    RecruiterOwnerErrorCodes.NotFound,
                    $"User '{request.OwnerUserAccountId.Value}' is not a member of this organisation.");
            }

            if (targetMembership.Status != MembershipStatus.Active)
            {
                _logger.LogWarning(
                    "Target owner {TargetOwnerId} has inactive status {Status} in organisation {OrganisationId}.",
                    request.OwnerUserAccountId.Value,
                    targetMembership.Status,
                    request.OrganisationId);

                return RecruiterOwnerAssignmentResult.Fail(
                    RecruiterOwnerErrorCodes.MembershipInactive,
                    "Target owner's membership is inactive or suspended.");
            }

            if (!targetMembership.CanManageJobs())
            {
                _logger.LogWarning(
                    "Target owner {TargetOwnerId} role {Role} cannot manage candidate relationships.",
                    request.OwnerUserAccountId.Value,
                    targetMembership.Role);

                return RecruiterOwnerAssignmentResult.Fail(
                    RecruiterOwnerErrorCodes.RoleNotAllowed,
                    "Target owner must have an active recruiter, admin, or owner role in the organisation.");
            }
        }

        var rel = await _repository.GetRelationshipAsync(
            request.OrganisationId,
            request.CandidateProfileId,
            ct);

        if (rel == null)
        {
            return RecruiterOwnerAssignmentResult.Fail(
                RecruiterOwnerErrorCodes.NotFound,
                $"Recruiting relationship for Candidate '{request.CandidateProfileId}' was not found.");
        }

        if (rel.BlockedAt.HasValue)
        {
            _logger.LogWarning(
                "Cannot assign owner to blocked relationship {RelationshipId}.",
                rel.Id);

            return RecruiterOwnerAssignmentResult.Fail(
                RecruiterOwnerErrorCodes.CandidateBlocked,
                "Cannot assign owner to a blocked candidate relationship.");
        }

        rel.AssignOwner(request.OwnerUserAccountId);
        rel.RecordInteraction();

        await _repository.SaveRelationshipAsync(rel, ct);

        _logger.LogInformation(
            "Assigned owner {OwnerId} to relationship {RelationshipId} for candidate {CandidateId}.",
            request.OwnerUserAccountId,
            rel.Id,
            request.CandidateProfileId);

        return RecruiterOwnerAssignmentResult.Success(MapToDto(rel));
    }

    public Task<RecruiterOwnerAssignmentResult> ClearOwnerAsync(
        Guid organisationId,
        Guid candidateProfileId,
        Guid? callerUserId = null,
        CancellationToken ct = default)
    {
        return AssignOwnerAsync(
            new AssignRecruiterOwnerRequest(organisationId, candidateProfileId, null, callerUserId),
            ct);
    }

    public async Task<ReassignMemberRelationshipsResult> ReassignOrClearMemberRelationshipsAsync(
        ReassignRemovedMemberRelationshipsRequest request,
        CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.OrganisationId == Guid.Empty)
        {
            return ReassignMemberRelationshipsResult.Fail(
                RecruiterOwnerErrorCodes.ValidationFailed,
                "OrganisationId cannot be empty.");
        }

        if (request.RemovedUserAccountId == Guid.Empty)
        {
            return ReassignMemberRelationshipsResult.Fail(
                RecruiterOwnerErrorCodes.ValidationFailed,
                "RemovedUserAccountId cannot be empty.");
        }

        // Caller authorization check
        if (request.CallerUserId.HasValue && request.CallerUserId.Value != Guid.Empty)
        {
            var callerMembership = await _repository.GetMembershipAsync(
                request.OrganisationId,
                request.CallerUserId.Value,
                ct);

            if (callerMembership == null || (!callerMembership.CanManageJobs() && !callerMembership.CanManageTeam()))
            {
                _logger.LogWarning(
                    "Forbidden: Caller {CallerUserId} lacks permission to reassign member relationships in organisation {OrganisationId}.",
                    request.CallerUserId.Value,
                    request.OrganisationId);

                return ReassignMemberRelationshipsResult.Fail(
                    RecruiterOwnerErrorCodes.Forbidden,
                    "Caller lacks permission to reassign organisation candidate ownership.");
            }
        }

        // Validate replacement user if specified
        if (request.ReplacementUserAccountId.HasValue && request.ReplacementUserAccountId.Value != Guid.Empty)
        {
            var replacementMembership = await _repository.GetMembershipAsync(
                request.OrganisationId,
                request.ReplacementUserAccountId.Value,
                ct);

            if (replacementMembership == null)
            {
                return ReassignMemberRelationshipsResult.Fail(
                    RecruiterOwnerErrorCodes.NotFound,
                    $"Replacement user '{request.ReplacementUserAccountId.Value}' is not a member of this organisation.");
            }

            if (replacementMembership.Status != MembershipStatus.Active)
            {
                return ReassignMemberRelationshipsResult.Fail(
                    RecruiterOwnerErrorCodes.MembershipInactive,
                    "Replacement user's membership is inactive or suspended.");
            }

            if (!replacementMembership.CanManageJobs())
            {
                return ReassignMemberRelationshipsResult.Fail(
                    RecruiterOwnerErrorCodes.RoleNotAllowed,
                    "Replacement user must have an active recruiter, admin, or owner role.");
            }
        }

        var relationships = await _repository.GetRelationshipsByOwnerAsync(
            request.OrganisationId,
            request.RemovedUserAccountId,
            ct);

        foreach (var rel in relationships)
        {
            rel.AssignOwner(request.ReplacementUserAccountId);
            rel.RecordInteraction();
        }

        await _repository.SaveRelationshipsAsync(relationships, ct);

        _logger.LogInformation(
            "Reassigned {Count} relationships from member {RemovedMemberId} to replacement {ReplacementMemberId} in organisation {OrganisationId}.",
            relationships.Count,
            request.RemovedUserAccountId,
            request.ReplacementUserAccountId,
            request.OrganisationId);

        return ReassignMemberRelationshipsResult.Success(
            relationships.Count,
            request.ReplacementUserAccountId);
    }

    private static RecruitingRelationshipDto MapToDto(EmployerCandidateRelationship rel)
    {
        var linkedJobIds = rel.LinkedJobs.Select(j => j.JobPostingId).Distinct().ToList();

        return new RecruitingRelationshipDto(
            rel.Id,
            rel.OrganisationId,
            rel.CandidateProfileId,
            rel.Stage,
            rel.Source,
            rel.OwnerUserAccountId,
            rel.FirstInteractionAt,
            rel.LastInteractionAt,
            rel.DoNotContact,
            rel.BlockedAt.HasValue,
            rel.BlockedAt,
            linkedJobIds,
            rel.CreatedAt,
            rel.UpdatedAt);
    }
}
