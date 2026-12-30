using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E05;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E03.Implement;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
/// Creates a new JobPosting draft for an organisation after validating
/// active membership and canonical taxonomy references.
/// </summary>
public sealed class CreateJobDraftService(
    IOrganisationRepository organisationRepository,
    IOrganisationMembershipRepository membershipRepository,
    IJobPostingRepository jobPostingRepository,
    IJobPostingRoleRepository jobPostingRoleRepository,
    ITaxonomyLookupRepository taxonomyLookupRepository,
    IJobDraftLocationStore locationStore,
    IJobDraftRequirementReferences requirementReferences,
    ILogger<CreateJobDraftService> logger)
{
    public async Task<CreateJobDraftResult> CreateAsync(
        CreateJobDraftRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate request fields
        if (request.OrganisationId == Guid.Empty)
        {
            logger.LogWarning("CreateJobDraft rejected: OrganisationId is empty.");
            return CreateJobDraftResult.Fail(CreateJobDraftErrorCodes.ValidationFailed, "OrganisationId must not be empty.");
        }

        if (request.CallerUserAccountId == Guid.Empty)
        {
            logger.LogWarning("CreateJobDraft rejected: CallerUserAccountId is empty.");
            return CreateJobDraftResult.Fail(CreateJobDraftErrorCodes.ValidationFailed, "CallerUserAccountId must not be empty.");
        }

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            logger.LogWarning("CreateJobDraft rejected: Title is empty.");
            return CreateJobDraftResult.Fail(CreateJobDraftErrorCodes.ValidationFailed, "Title must not be empty.");
        }

        if (string.IsNullOrWhiteSpace(request.Description))
        {
            logger.LogWarning("CreateJobDraft rejected: Description is empty.");
            return CreateJobDraftResult.Fail(CreateJobDraftErrorCodes.ValidationFailed, "Description must not be empty.");
        }

        if (request.VacancyCount.HasValue && request.VacancyCount.Value <= 0)
        {
            logger.LogWarning("CreateJobDraft rejected: VacancyCount must be positive.");
            return CreateJobDraftResult.Fail(CreateJobDraftErrorCodes.ValidationFailed, "VacancyCount must be positive.");
        }

        // 2. Authorize: caller must be an active member of the organisation
        var membership = await membershipRepository.GetAsync(
            request.OrganisationId, request.CallerUserAccountId, cancellationToken);

        if (membership is null || membership.Status != MembershipStatus.Active)
        {
            logger.LogWarning(
                "CreateJobDraft rejected: active membership required for organisation {OrgId} by user {UserId}",
                request.OrganisationId, request.CallerUserAccountId);
            return CreateJobDraftResult.Fail(CreateJobDraftErrorCodes.MembershipRequired, "Active organisation membership is required.");
        }

        // Authorize: caller must have a role that allows job management
        if (!membership.CanManageJobs())
        {
            logger.LogWarning(
                "CreateJobDraft rejected: caller {UserId} lacks job-management role in org {OrgId}",
                request.CallerUserAccountId, request.OrganisationId);
            return CreateJobDraftResult.Fail(CreateJobDraftErrorCodes.RoleNotAllowed, "Caller does not have permission to manage jobs.");
        }

        // Validate organisation exists
        var organisation = await organisationRepository.GetByIdAsync(request.OrganisationId, cancellationToken);

        if (organisation is null)
        {
            logger.LogWarning("CreateJobDraft rejected: Organisation {OrgId} not found.", request.OrganisationId);
            return CreateJobDraftResult.Fail(CreateJobDraftErrorCodes.OrganisationNotFound, $"Organisation {request.OrganisationId} not found.");
        }

        // 4. Validate canonical role reference
        var roles = await taxonomyLookupRepository.GetRolesAsync(
            null, null, null, true, cancellationToken);

        var role = roles.FirstOrDefault(r => r.Id == request.RoleId);

        if (role is null)
        {
            logger.LogWarning("CreateJobDraft rejected: RoleId {RoleId} not found or inactive.", request.RoleId);
            return CreateJobDraftResult.Fail(CreateJobDraftErrorCodes.RoleNotFound, $"Role {request.RoleId} not found or inactive.");
        }

        // 5. Validate specialisation belongs to the role (if specified)
        if (request.SpecialisationId.HasValue && request.SpecialisationId.Value > 0)
        {
            var specialisations = await taxonomyLookupRepository.GetSpecialisationsAsync(
                request.RoleId, null, true, cancellationToken);

            var spec = specialisations.FirstOrDefault(s => s.Id == request.SpecialisationId.Value);

            if (spec is null)
            {
                logger.LogWarning(
                    "CreateJobDraft rejected: SpecialisationId {SpecId} not found for RoleId {RoleId}.",
                    request.SpecialisationId.Value, request.RoleId);
                return CreateJobDraftResult.Fail(
                    CreateJobDraftErrorCodes.SpecialisationNotFound,
                    $"Specialisation {request.SpecialisationId.Value} not found for role {request.RoleId}.");
            }
        }

        // 6. Validate work context belongs to the role (if specified)
        if (request.WorkContextId.HasValue && request.WorkContextId.Value > 0)
        {
            var workContexts = await taxonomyLookupRepository.GetWorkContextsAsync(
                request.RoleId, null, true, cancellationToken);

            var wc = workContexts.FirstOrDefault(w => w.Id == request.WorkContextId.Value);

            if (wc is null)
            {
                logger.LogWarning(
                    "CreateJobDraft rejected: WorkContextId {WcId} not found for RoleId {RoleId}.",
                    request.WorkContextId.Value, request.RoleId);
                return CreateJobDraftResult.Fail(
                    CreateJobDraftErrorCodes.WorkContextNotFound,
                    $"WorkContext {request.WorkContextId.Value} not found for role {request.RoleId}.");
            }
        }

        if (request.Locations is { } locations &&
            await DraftJobLocationValidation.GetErrorAsync(locations, locationStore, cancellationToken) is { } error)
        {
            return CreateJobDraftResult.Fail(CreateJobDraftErrorCodes.ValidationFailed, error);
        }

        if (request.Requirements is { } requirements &&
            await DraftJobRequirements.GetErrorAsync(requirements, requirementReferences, cancellationToken) is { } requirementError)
        {
            return CreateJobDraftResult.Fail(CreateJobDraftErrorCodes.ValidationFailed, requirementError.Message,
                errorField: requirementError.Field);
        }

        // 7. Create domain entities
        var jobPosting = JobPosting.Create(
            organisationId: request.OrganisationId,
            title: request.Title.Trim(),
            description: request.Description.Trim(),
            engagementMode: request.EngagementMode,
            vacancyCount: request.VacancyCount,
            urgency: request.Urgency,
            expiresAt: request.ExpiresAt);

        var jobPostingRole = JobPostingRole.Create(
            jobPostingId: jobPosting.Id,
            roleId: request.RoleId,
            specialisationId: request.SpecialisationId,
            workContextId: request.WorkContextId);

        if (request.Locations is { } draftLocations)
        {
            for (var index = 0; index < draftLocations.Count; index++)
            {
                var location = draftLocations[index];
                jobPosting.JobLocations.Add(JobLocation.Create(jobPosting.Id, geographyId: location.GeographyId,
                    candidateRadiusKm: location.CandidateRadiusKm, isPrimary: index == 0));
            }
        }

        if (request.Requirements is { } selectedRequirements)
            DraftJobRequirements.Apply(jobPosting, selectedRequirements);

        // 8. Persist transactionally (one SaveChanges call)
        jobPosting.AssignCreator(request.CallerUserAccountId);
        await jobPostingRepository.AddAsync(jobPosting, cancellationToken);
        await jobPostingRoleRepository.AddAsync(jobPostingRole, cancellationToken);
        await jobPostingRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Job draft {JobId} created for organisation {OrgId} by user {UserId}",
            jobPosting.Id, request.OrganisationId, request.CallerUserAccountId);

        return CreateJobDraftResult.Ok(jobPosting.Id, jobPosting.Title, jobPosting.Status, request.OrganisationId);
    }
}
