using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E05;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E03.Implement;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
/// Updates an existing JobPosting draft. Patches only editable fields
/// when the posting is in a mutable state (not Published/Closed/Cancelled/Expired).
/// Reconciles the role, locations and supplied requirement groups without duplicate rows.
/// </summary>
public sealed class UpdateJobDraftService(
    IOrganisationRepository organisationRepository,
    IOrganisationMembershipRepository membershipRepository,
    IJobPostingRepository jobPostingRepository,
    IJobPostingRoleRepository jobPostingRoleRepository,
    ITaxonomyLookupRepository taxonomyLookupRepository,
    IJobDraftLocationStore locationStore,
    IJobDraftRequirementReferences requirementReferences,
    IJobDraftRequirementStore requirementStore,
    ILogger<UpdateJobDraftService> logger)
{
    public async Task<UpdateJobDraftResult> UpdateAsync(
        UpdateJobDraftRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate request fields
        if (request.JobPostingId == Guid.Empty)
        {
            logger.LogWarning("UpdateJobDraft rejected: JobPostingId is empty.");
            return UpdateJobDraftResult.Fail(UpdateJobDraftErrorCodes.ValidationFailed, "JobPostingId must not be empty.");
        }

        if (request.OrganisationId == Guid.Empty)
        {
            logger.LogWarning("UpdateJobDraft rejected: OrganisationId is empty.");
            return UpdateJobDraftResult.Fail(UpdateJobDraftErrorCodes.ValidationFailed, "OrganisationId must not be empty.");
        }

        if (request.CallerUserAccountId == Guid.Empty)
        {
            logger.LogWarning("UpdateJobDraft rejected: CallerUserAccountId is empty.");
            return UpdateJobDraftResult.Fail(UpdateJobDraftErrorCodes.ValidationFailed, "CallerUserAccountId must not be empty.");
        }

        // 2. Authorize: caller must be an active member of the organisation
        var membership = await membershipRepository.GetAsync(
            request.OrganisationId, request.CallerUserAccountId, cancellationToken);

        if (membership is null || membership.Status != MembershipStatus.Active)
        {
            logger.LogWarning(
                "UpdateJobDraft rejected: active membership required for organisation {OrgId} by user {UserId}",
                request.OrganisationId, request.CallerUserAccountId);
            return UpdateJobDraftResult.Fail(UpdateJobDraftErrorCodes.MembershipRequired, "Active organisation membership is required.");
        }

        // Authorize: caller must have a role that allows job management
        if (!membership.CanManageJobs())
        {
            logger.LogWarning(
                "UpdateJobDraft rejected: caller {UserId} lacks job-management role in org {OrgId}",
                request.CallerUserAccountId, request.OrganisationId);
            return UpdateJobDraftResult.Fail(UpdateJobDraftErrorCodes.RoleNotAllowed, "Caller does not have permission to manage jobs.");
        }

        // 3. Validate organisation exists
        var organisation = await organisationRepository.GetByIdAsync(request.OrganisationId, cancellationToken);

        if (organisation is null)
        {
            logger.LogWarning("UpdateJobDraft rejected: Organisation {OrgId} not found.", request.OrganisationId);
            return UpdateJobDraftResult.Fail(UpdateJobDraftErrorCodes.OrganisationNotFound, $"Organisation {request.OrganisationId} not found.");
        }

        var requirements = DraftJobRequirements.HasPatch(request.Requirements) ? request.Requirements : null;
        if (request.Locations is null && requirements is null)
            return await UpdateOwnedJobAsync(request, null, cancellationToken);

        // Serialize collection replacements with authoring and publication for this organisation.
        return await locationStore.WithOrganisationLockAsync(request.OrganisationId,
            () => UpdateOwnedJobAsync(request, requirements, cancellationToken), cancellationToken);
    }

    private async Task<UpdateJobDraftResult> UpdateOwnedJobAsync(
        UpdateJobDraftRequest request, DraftJobRequirementsInput? requirements, CancellationToken cancellationToken)
    {
        // 4. Load existing job posting
        var jobPosting = await jobPostingRepository.GetByIdAsync(request.JobPostingId, cancellationToken);

        if (jobPosting is null)
        {
            logger.LogWarning("UpdateJobDraft rejected: JobPosting {JobId} not found.", request.JobPostingId);
            return UpdateJobDraftResult.Fail(UpdateJobDraftErrorCodes.JobPostingNotFound, $"Job posting {request.JobPostingId} not found.");
        }

        // 5. Verify ownership
        if (jobPosting.OrganisationId != request.OrganisationId)
        {
            logger.LogWarning(
                "UpdateJobDraft rejected: JobPosting {JobId} does not belong to Organisation {OrgId}.",
                request.JobPostingId, request.OrganisationId);
            return UpdateJobDraftResult.Fail(UpdateJobDraftErrorCodes.ValidationFailed, "Job posting does not belong to the specified organisation.");
        }

        // 6. Validate job is in a mutable state
        if (jobPosting.Status == DraftStatus.Published || jobPosting.Status == DraftStatus.Closed
            || jobPosting.Status == DraftStatus.Cancelled || jobPosting.Status == DraftStatus.Expired)
        {
            logger.LogWarning(
                "UpdateJobDraft rejected: JobPosting {JobId} is in {Status} state and cannot be edited.",
                request.JobPostingId, jobPosting.Status);
            return UpdateJobDraftResult.Fail(UpdateJobDraftErrorCodes.JobPostingNotEditable, $"Cannot update a {jobPosting.Status} job posting.");
        }

        // 7. Apply field updates (patch semantics — only provided fields change)
        var title = request.Title ?? jobPosting.Title;
        var description = request.Description ?? jobPosting.Description;
        var engagementMode = request.EngagementMode ?? jobPosting.EngagementMode;
        var vacancyCount = request.VacancyCount ?? jobPosting.VacancyCount;
        var urgency = request.Urgency ?? jobPosting.Urgency;
        var expiresAt = request.ExpiresAt ?? jobPosting.ExpiresAt;

        // Validate provided fields before applying any changes
        if (request.Title != null && string.IsNullOrWhiteSpace(request.Title))
        {
            logger.LogWarning("UpdateJobDraft rejected: Title must not be empty.");
            return UpdateJobDraftResult.Fail(UpdateJobDraftErrorCodes.ValidationFailed, "Title must not be empty.");
        }

        if (request.Description != null && string.IsNullOrWhiteSpace(request.Description))
        {
            logger.LogWarning("UpdateJobDraft rejected: Description must not be empty.");
            return UpdateJobDraftResult.Fail(UpdateJobDraftErrorCodes.ValidationFailed, "Description must not be empty.");
        }

        if (request.VacancyCount.HasValue && request.VacancyCount.Value <= 0)
        {
            logger.LogWarning("UpdateJobDraft rejected: VacancyCount must be positive.");
            return UpdateJobDraftResult.Fail(UpdateJobDraftErrorCodes.ValidationFailed, "VacancyCount must be positive.");
        }

        if (request.Locations is { } locations)
        {
            if (jobPosting.Status is not (DraftStatus.Draft or DraftStatus.Paused))
            {
                return UpdateJobDraftResult.Fail(UpdateJobDraftErrorCodes.JobPostingNotEditable,
                    "Locations can only be edited on draft or paused jobs.");
            }

            var error = await DraftJobLocationValidation.GetErrorAsync(locations, locationStore, cancellationToken);
            if (error is not null)
            {
                return UpdateJobDraftResult.Fail(UpdateJobDraftErrorCodes.ValidationFailed, error);
            }
        }

        if (requirements is not null)
        {
            if (jobPosting.Status is not (DraftStatus.Draft or DraftStatus.Paused))
                return UpdateJobDraftResult.Fail(UpdateJobDraftErrorCodes.JobPostingNotEditable,
                    "Requirements can only be edited on draft or paused jobs.");

            if (await DraftJobRequirements.GetErrorAsync(requirements, requirementReferences, cancellationToken) is { } error)
                return UpdateJobDraftResult.Fail(UpdateJobDraftErrorCodes.ValidationFailed, error.Message,
                    errorField: error.Field);
        }

        // Validate references before changing tracked fields or child collections.
        if (request.RoleId.HasValue)
        {
            // Validate canonical role reference
            var roles = await taxonomyLookupRepository.GetRolesAsync(null, null, null, true, cancellationToken);
            var role = roles.FirstOrDefault(r => r.Id == request.RoleId.Value);

            if (role is null)
            {
                logger.LogWarning("UpdateJobDraft rejected: RoleId {RoleId} not found or inactive.", request.RoleId.Value);
                return UpdateJobDraftResult.Fail(UpdateJobDraftErrorCodes.RoleNotFound, $"Role {request.RoleId} not found or inactive.");
            }

            // Validate specialisation belongs to the role (if specified)
            if (request.SpecialisationId.HasValue && request.SpecialisationId.Value > 0)
            {
                var specialisations = await taxonomyLookupRepository.GetSpecialisationsAsync(
                    request.RoleId.Value, null, true, cancellationToken);

                var spec = specialisations.FirstOrDefault(s => s.Id == request.SpecialisationId.Value);

                if (spec is null)
                {
                    logger.LogWarning(
                        "UpdateJobDraft rejected: SpecialisationId {SpecId} not found for RoleId {RoleId}.",
                        request.SpecialisationId.Value, request.RoleId.Value);
                    return UpdateJobDraftResult.Fail(
                        UpdateJobDraftErrorCodes.SpecialisationNotFound,
                        $"Specialisation {request.SpecialisationId.Value} not found for role {request.RoleId.Value}.");
                }
            }

            // Validate work context belongs to the role (if specified)
            if (request.WorkContextId.HasValue && request.WorkContextId.Value > 0)
            {
                var workContexts = await taxonomyLookupRepository.GetWorkContextsAsync(
                    request.RoleId.Value, null, true, cancellationToken);

                var wc = workContexts.FirstOrDefault(w => w.Id == request.WorkContextId.Value);

                if (wc is null)
                {
                    logger.LogWarning(
                        "UpdateJobDraft rejected: WorkContextId {WcId} not found for RoleId {RoleId}.",
                        request.WorkContextId.Value, request.RoleId.Value);
                    return UpdateJobDraftResult.Fail(
                        UpdateJobDraftErrorCodes.WorkContextNotFound,
                        $"WorkContext {request.WorkContextId.Value} not found for role {request.RoleId.Value}.");
                }
            }
        }

        if (request.Locations is not null)
            await locationStore.LoadLocationsAsync(jobPosting, cancellationToken);
        if (requirements is not null)
            await requirementStore.LoadAsync(jobPosting, requirements, cancellationToken);

        jobPosting.UpdateDetails(title, description, engagementMode, vacancyCount, urgency, expiresAt);

        if (request.Locations is not null)
            await ReconcileLocationsAsync(jobPosting, request.Locations, cancellationToken);
        if (requirements is not null)
            DraftJobRequirements.Apply(jobPosting, requirements, requirementStore.TrackAdded);

        if (request.RoleId.HasValue)
        {
            var existingRole = await jobPostingRoleRepository.GetByJobPostingIdAsync(request.JobPostingId, cancellationToken);

            if (existingRole != null)
            {
                existingRole.SetRole(request.RoleId.Value);
                existingRole.SetSpecialisation(request.SpecialisationId);
                existingRole.SetWorkContext(request.WorkContextId);
            }
            else
            {
                var jobPostingRole = JobPostingRole.Create(
                    jobPostingId: request.JobPostingId,
                    roleId: request.RoleId.Value,
                    specialisationId: request.SpecialisationId,
                    workContextId: request.WorkContextId);

                await jobPostingRoleRepository.AddAsync(jobPostingRole, cancellationToken);
            }
        }

        // 9. Persist transactionally (one SaveChanges call)
        await jobPostingRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Job draft {JobId} updated for organisation {OrgId} by user {UserId}",
            jobPosting.Id, request.OrganisationId, request.CallerUserAccountId);

        return UpdateJobDraftResult.Ok(jobPosting.Id, jobPosting.Title, jobPosting.Status, request.OrganisationId);
    }

    private async Task ReconcileLocationsAsync(JobPosting job, IReadOnlyList<DraftJobLocationInput> locations,
        CancellationToken cancellationToken)
    {
        var existing = job.JobLocations
            .Where(location => location.GeographyId.HasValue)
            .OrderByDescending(location => location.IsPrimary)
            .ThenBy(location => location.CreatedAt)
            .ThenBy(location => location.Id)
            .GroupBy(location => location.GeographyId!.Value)
            .ToDictionary(group => group.Key, group => group.First());

        var retained = new HashSet<Guid>();
        for (var index = 0; index < locations.Count; index++)
        {
            var input = locations[index];
            var isPrimary = index == 0;
            if (existing.TryGetValue(input.GeographyId, out var location))
            {
                location.SetPrimary(isPrimary);
                location.SetCandidateRadius(input.CandidateRadiusKm);
            }
            else
            {
                location = JobLocation.Create(job.Id, geographyId: input.GeographyId,
                    candidateRadiusKm: input.CandidateRadiusKm, isPrimary: isPrimary);
                job.JobLocations.Add(location);
                await locationStore.AddAsync(location, cancellationToken);
            }
            retained.Add(location.Id);
        }

        foreach (var location in job.JobLocations.Where(location => !retained.Contains(location.Id)).ToArray())
            job.JobLocations.Remove(location);
    }
}
