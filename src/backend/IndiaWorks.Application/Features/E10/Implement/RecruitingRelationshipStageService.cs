using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E10;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E10.Implement;

public sealed class RecruitingRelationshipStageService : IRecruitingRelationshipStageService
{
    private readonly IRecruitingRelationshipStageRepository _repository;
    private readonly ILogger<RecruitingRelationshipStageService> _logger;

    public RecruitingRelationshipStageService(
        IRecruitingRelationshipStageRepository repository,
        ILogger<RecruitingRelationshipStageService> logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<RecruitingRelationshipStageResult> UpsertStageAsync(
        RecruitingRelationshipStageRequest request,
        CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.OrganisationId == Guid.Empty)
        {
            return RecruitingRelationshipStageResult.Fail(
                RecruitingRelationshipErrorCodes.ValidationFailed,
                "OrganisationId cannot be empty.");
        }

        if (request.CandidateProfileId == Guid.Empty)
        {
            return RecruitingRelationshipStageResult.Fail(
                RecruitingRelationshipErrorCodes.ValidationFailed,
                "CandidateProfileId cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(request.Stage))
        {
            return RecruitingRelationshipStageResult.Fail(
                RecruitingRelationshipErrorCodes.ValidationFailed,
                "Stage cannot be empty.");
        }

        var normalizedStage = request.Stage.Trim().ToUpperInvariant();
        if (!RelationshipStage.IsValid(normalizedStage))
        {
            return RecruitingRelationshipStageResult.Fail(
                RecruitingRelationshipErrorCodes.ValidationFailed,
                $"Invalid relationship stage: '{request.Stage}'.");
        }

        if (request.Source != null && !RelationshipSource.IsValid(request.Source))
        {
            return RecruitingRelationshipStageResult.Fail(
                RecruitingRelationshipErrorCodes.ValidationFailed,
                $"Invalid relationship source: '{request.Source}'.");
        }

        // Authorization check if caller user is specified
        if (request.CallerUserId.HasValue && request.CallerUserId.Value != Guid.Empty)
        {
            var isMember = await _repository.IsUserOrganisationMemberAsync(
                request.OrganisationId,
                request.CallerUserId.Value,
                ct);

            if (!isMember)
            {
                _logger.LogWarning(
                    "Forbidden: Caller {CallerUserId} is not an authorized member of organisation {OrganisationId}.",
                    request.CallerUserId.Value,
                    request.OrganisationId);

                return RecruitingRelationshipStageResult.Fail(
                    RecruitingRelationshipErrorCodes.Forbidden,
                    "Caller is not an authorized member of the organisation.");
            }
        }

        // Tenancy check: if job posting is linked, verify it belongs to this organisation
        if (request.JobPostingId.HasValue && request.JobPostingId.Value != Guid.Empty)
        {
            var job = await _repository.GetJobPostingAsync(request.JobPostingId.Value, ct);
            if (job == null)
            {
                return RecruitingRelationshipStageResult.Fail(
                    RecruitingRelationshipErrorCodes.NotFound,
                    $"Job posting '{request.JobPostingId.Value}' was not found.");
            }

            if (job.OrganisationId != request.OrganisationId)
            {
                _logger.LogWarning(
                    "Forbidden: Job posting {JobPostingId} does not belong to organisation {OrganisationId}.",
                    request.JobPostingId.Value,
                    request.OrganisationId);

                return RecruitingRelationshipStageResult.Fail(
                    RecruitingRelationshipErrorCodes.Forbidden,
                    "Job posting does not belong to the specified organisation.");
            }
        }

        // Verify CandidateProfile existence
        var candidateExists = await _repository.CandidateExistsAsync(request.CandidateProfileId, ct);
        if (!candidateExists)
        {
            return RecruitingRelationshipStageResult.Fail(
                RecruitingRelationshipErrorCodes.NotFound,
                $"Candidate profile '{request.CandidateProfileId}' was not found.");
        }

        var existingRel = await _repository.GetRelationshipAsync(
            request.OrganisationId,
            request.CandidateProfileId,
            ct);

        if (existingRel == null)
        {
            // Creation path
            if (!RelationshipStageTransitions.IsAllowedInitialStage(normalizedStage))
            {
                _logger.LogWarning(
                    "Invalid initial stage {Stage} requested for new relationship between Org {OrganisationId} and Candidate {CandidateId}.",
                    normalizedStage,
                    request.OrganisationId,
                    request.CandidateProfileId);

                return RecruitingRelationshipStageResult.Fail(
                    RecruitingRelationshipErrorCodes.InvalidStageTransition,
                    $"Initial stage '{normalizedStage}' is not allowed for a new candidate relationship. Must be NEW, SAVED, CONTACTED, or SCREENING.");
            }

            var source = request.Source?.Trim().ToUpperInvariant() ?? RelationshipSource.Application;

            var newRel = EmployerCandidateRelationship.Create(
                request.OrganisationId,
                request.CandidateProfileId,
                normalizedStage,
                source,
                request.OwnerUserAccountId);

            if (request.JobPostingId.HasValue && request.JobPostingId.Value != Guid.Empty)
            {
                newRel.LinkJob(request.JobPostingId.Value, request.CandidateApplicationId);
            }

            await _repository.SaveRelationshipAsync(newRel, isNew: true, ct);

            _logger.LogInformation(
                "Created recruiting relationship {RelationshipId} for Org {OrganisationId} and Candidate {CandidateId} with stage {Stage}.",
                newRel.Id,
                request.OrganisationId,
                request.CandidateProfileId,
                normalizedStage);

            return RecruitingRelationshipStageResult.Success(MapToDto(newRel));
        }
        else
        {
            // Update path
            if (existingRel.BlockedAt.HasValue)
            {
                _logger.LogWarning(
                    "CandidateBlocked: Candidate {CandidateId} is blocked in organisation {OrganisationId}.",
                    request.CandidateProfileId,
                    request.OrganisationId);

                return RecruitingRelationshipStageResult.Fail(
                    RecruitingRelationshipErrorCodes.CandidateBlocked,
                    "Cannot update relationship stage for a blocked candidate.");
            }

            if (!RelationshipStageTransitions.CanTransition(existingRel.Stage, normalizedStage))
            {
                _logger.LogWarning(
                    "InvalidStageTransition: Cannot transition candidate from {CurrentStage} to {TargetStage} in relationship {RelationshipId}.",
                    existingRel.Stage,
                    normalizedStage,
                    existingRel.Id);

                return RecruitingRelationshipStageResult.Fail(
                    RecruitingRelationshipErrorCodes.InvalidStageTransition,
                    $"Cannot transition candidate from stage '{existingRel.Stage}' to '{normalizedStage}'.");
            }

            existingRel.UpdateStage(normalizedStage);

            if (request.JobPostingId.HasValue && request.JobPostingId.Value != Guid.Empty)
            {
                existingRel.LinkJob(request.JobPostingId.Value, request.CandidateApplicationId);
            }

            if (request.OwnerUserAccountId.HasValue)
            {
                existingRel.AssignOwner(request.OwnerUserAccountId.Value);
            }

            await _repository.SaveRelationshipAsync(existingRel, isNew: false, ct);

            _logger.LogInformation(
                "Updated recruiting relationship {RelationshipId} stage to {Stage}.",
                existingRel.Id,
                normalizedStage);

            return RecruitingRelationshipStageResult.Success(MapToDto(existingRel));
        }
    }

    public async Task<RecruitingRelationshipStageResult> GetRelationshipAsync(
        Guid organisationId,
        Guid candidateProfileId,
        Guid? callerUserId = null,
        CancellationToken ct = default)
    {
        if (organisationId == Guid.Empty)
        {
            return RecruitingRelationshipStageResult.Fail(
                RecruitingRelationshipErrorCodes.ValidationFailed,
                "OrganisationId cannot be empty.");
        }

        if (candidateProfileId == Guid.Empty)
        {
            return RecruitingRelationshipStageResult.Fail(
                RecruitingRelationshipErrorCodes.ValidationFailed,
                "CandidateProfileId cannot be empty.");
        }

        if (callerUserId.HasValue && callerUserId.Value != Guid.Empty)
        {
            var isMember = await _repository.IsUserOrganisationMemberAsync(
                organisationId,
                callerUserId.Value,
                ct);

            if (!isMember)
            {
                return RecruitingRelationshipStageResult.Fail(
                    RecruitingRelationshipErrorCodes.Forbidden,
                    "Caller is not an authorized member of the organisation.");
            }
        }

        var rel = await _repository.GetRelationshipAsync(organisationId, candidateProfileId, ct);
        if (rel == null)
        {
            return RecruitingRelationshipStageResult.Fail(
                RecruitingRelationshipErrorCodes.NotFound,
                "Relationship between the organisation and candidate profile was not found.");
        }

        return RecruitingRelationshipStageResult.Success(MapToDto(rel));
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
