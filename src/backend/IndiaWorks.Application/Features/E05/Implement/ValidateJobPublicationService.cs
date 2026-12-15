using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E05;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E03.Implement;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
/// Validates a job posting before publication: required fields, positive vacancy/pay ranges,
/// primary location, role-specific hard requirements, and closing dates.
/// </summary>
public sealed class ValidateJobPublicationService(
    IOrganisationRepository organisationRepository,
    IOrganisationMembershipRepository membershipRepository,
    IJobPostingRepository jobPostingRepository,
    IJobPostingRoleRepository jobPostingRoleRepository,
    ITaxonomyLookupRepository taxonomyLookupRepository,
    IJobLocationRepository jobLocationRepository,
    ICompensationPackageRepository compensationRepository,
    IJobCredentialRequirementRepository credentialRequirementRepository,
    IJobEducationRequirementRepository educationRequirementRepository,
    IJobSkillRequirementRepository skillRequirementRepository,
    IJobLanguageRequirementRepository languageRequirementRepository,
    IJobExperienceRequirementRepository experienceRequirementRepository,
    ILogger<ValidateJobPublicationService> logger)
{
    public async Task<ValidateJobPublicationResult> ValidateAsync(
        ValidateJobPublicationRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate request fields
        if (request.JobPostingId == Guid.Empty)
        {
            logger.LogWarning("ValidateJobPublication rejected: JobPostingId is empty.");
            return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.ValidationFailed, "JobPostingId must not be empty.");
        }

        if (request.OrganisationId == Guid.Empty)
        {
            logger.LogWarning("ValidateJobPublication rejected: OrganisationId is empty.");
            return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.ValidationFailed, "OrganisationId must not be empty.");
        }

        if (request.CallerUserAccountId == Guid.Empty)
        {
            logger.LogWarning("ValidateJobPublication rejected: CallerUserAccountId is empty.");
            return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.ValidationFailed, "CallerUserAccountId must not be empty.");
        }

        // 2. Authorize: caller must be an active member of the organisation
        var membership = await membershipRepository.GetAsync(
            request.OrganisationId, request.CallerUserAccountId, cancellationToken);

        if (membership is null || membership.Status != MembershipStatus.Active)
        {
            logger.LogWarning(
                "ValidateJobPublication rejected: active membership required for organisation {OrgId} by user {UserId}",
                request.OrganisationId, request.CallerUserAccountId);
            return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.MembershipRequired, "Active organisation membership is required.");
        }

        // Authorize: caller must have a role that allows job management
        if (!membership.CanManageJobs())
        {
            logger.LogWarning(
                "ValidateJobPublication rejected: caller {UserId} lacks job-management role in org {OrgId}",
                request.CallerUserAccountId, request.OrganisationId);
            return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.RoleNotAllowed, "Caller does not have permission to manage jobs.");
        }

        // 3. Validate organisation exists
        var organisation = await organisationRepository.GetByIdAsync(request.OrganisationId, cancellationToken);

        if (organisation is null)
        {
            logger.LogWarning("ValidateJobPublication rejected: Organisation {OrgId} not found.", request.OrganisationId);
            return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.OrganisationNotFound, $"Organisation {request.OrganisationId} not found.");
        }

        // 4. Load the job posting
        var jobPosting = await jobPostingRepository.GetByIdAsync(request.JobPostingId, cancellationToken);

        if (jobPosting is null)
        {
            logger.LogWarning("ValidateJobPublication rejected: JobPosting {JobId} not found.", request.JobPostingId);
            return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.JobPostingNotFound, $"Job posting {request.JobPostingId} not found.");
        }

        // 5. Verify ownership
        if (jobPosting.OrganisationId != request.OrganisationId)
        {
            logger.LogWarning(
                "ValidateJobPublication rejected: JobPosting {JobId} does not belong to Organisation {OrgId}.",
                request.JobPostingId, request.OrganisationId);
            return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.ValidationFailed, "Job posting does not belong to the specified organisation.");
        }

        // 6. Job must be in a mutable state (not already published/closed/cancelled/expired)
        if (jobPosting.Status == DraftStatus.Published || jobPosting.Status == DraftStatus.Closed
            || jobPosting.Status == DraftStatus.Cancelled || jobPosting.Status == DraftStatus.Expired)
        {
            logger.LogWarning(
                "ValidateJobPublication rejected: JobPosting {JobId} is in {Status} state and cannot be validated for publication.",
                request.JobPostingId, jobPosting.Status);
            return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.JobPostingNotDraft, $"Cannot validate a {jobPosting.Status} job posting.");
        }

        // 7. Validate required fields on the job posting
        if (string.IsNullOrWhiteSpace(jobPosting.Title))
        {
            logger.LogWarning("ValidateJobPublication rejected: JobPosting {JobId} has empty title.", request.JobPostingId);
            return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.ValidationFailed, "Job title must not be empty.");
        }

        if (string.IsNullOrWhiteSpace(jobPosting.Description))
        {
            logger.LogWarning("ValidateJobPublication rejected: JobPosting {JobId} has empty description.", request.JobPostingId);
            return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.ValidationFailed, "Job description must not be empty.");
        }

        // 8. Validate vacancy count is positive if specified
        if (jobPosting.VacancyCount.HasValue && jobPosting.VacancyCount.Value <= 0)
        {
            logger.LogWarning("ValidateJobPublication rejected: JobPosting {JobId} has non-positive vacancy count.", request.JobPostingId);
            return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.InvalidVacancyCount, "Vacancy count must be positive.");
        }

        // 9. Validate closing date: expiresAt must be in the future if specified
        if (jobPosting.ExpiresAt.HasValue && jobPosting.ExpiresAt.Value <= DateTime.UtcNow)
        {
            logger.LogWarning("ValidateJobPublication rejected: JobPosting {JobId} has expired closing date.", request.JobPostingId);
            return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.ExpiredClosingDate, "Closing date must be in the future.");
        }

        // 10. Validate primary location exists
        var locations = await jobLocationRepository.GetByJobPostingIdAsync(request.JobPostingId, cancellationToken);
        var primaryLocation = locations.FirstOrDefault(l => l.IsPrimary);

        if (primaryLocation is null)
        {
            logger.LogWarning("ValidateJobPublication rejected: JobPosting {JobId} has no primary location.", request.JobPostingId);
            return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.PrimaryLocationRequired, "A primary location is required for publication.");
        }

        // 11. Validate compensation ranges if present
        var compensation = await compensationRepository.GetByJobPostingIdAsync(request.JobPostingId, cancellationToken);

        if (compensation != null)
        {
            if (compensation.FixedGrossAmount.HasValue && compensation.FixedGrossAmount.Value < 0)
            {
                logger.LogWarning("ValidateJobPublication rejected: JobPosting {JobId} has negative fixed gross amount.", request.JobPostingId);
                return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.InvalidCompensation, "Fixed gross amount must be non-negative.");
            }

            if (compensation.GrossMinAmount.HasValue && compensation.GrossMaxAmount.HasValue
                && compensation.GrossMinAmount > compensation.GrossMaxAmount)
            {
                logger.LogWarning("ValidateJobPublication rejected: JobPosting {JobId} has invalid compensation range.", request.JobPostingId);
                return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.InvalidCompensation, "Gross minimum cannot exceed gross maximum.");
            }

            if (compensation.InHandAmount.HasValue && compensation.InHandAmount.Value < 0)
            {
                logger.LogWarning("ValidateJobPublication rejected: JobPosting {JobId} has negative in-hand amount.", request.JobPostingId);
                return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.InvalidCompensation, "In-hand amount must be non-negative.");
            }
        }

        // 12. Validate role-specific hard requirements
        // Load the job posting role to get the role context
        var jobPostingRole = await jobPostingRoleRepository.GetByJobPostingIdAsync(request.JobPostingId, cancellationToken);

        if (jobPostingRole != null)
        {
            // Validate required credentials have valid taxonomy references
            var credentialReqs = await credentialRequirementRepository.GetByJobPostingIdAsync(request.JobPostingId, cancellationToken);
            foreach (var req in credentialReqs.Where(r => r.Level == RequirementLevel.Required && r.ApplicationGate == ApplicationGate.Block))
            {
                if (req.CredentialTypeId <= 0)
                {
                    logger.LogWarning("ValidateJobPublication rejected: JobPosting {JobId} has required credential with invalid type id.", request.JobPostingId);
                    return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.RequiredCredentialMissing, "Required credential requirement must have a valid credential type id.");
                }
            }

            // Validate required education references valid taxonomy entries
            var educationReqs = await educationRequirementRepository.GetByJobPostingIdAsync(request.JobPostingId, cancellationToken);
            foreach (var req in educationReqs.Where(r => r.Level == RequirementLevel.Required && r.ApplicationGate == ApplicationGate.Block))
            {
                if (string.IsNullOrWhiteSpace(req.EducationLevelCode))
                {
                    logger.LogWarning("ValidateJobPublication rejected: JobPosting {JobId} has required education with empty level code.", request.JobPostingId);
                    return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.RequiredEducationMissing, "Required education requirement must have a valid level code.");
                }
            }

            // Validate required skills reference valid taxonomy entries
            var skillReqs = await skillRequirementRepository.GetByJobPostingIdAsync(request.JobPostingId, cancellationToken);
            foreach (var req in skillReqs.Where(r => r.Level == RequirementLevel.Required && r.ApplicationGate == ApplicationGate.Block))
            {
                var skills = await taxonomyLookupRepository.GetSkillsAsync(null, null, true, cancellationToken);
                var skill = skills.FirstOrDefault(s => s.Id == req.SkillId);
                if (skill is null)
                {
                    logger.LogWarning("ValidateJobPublication rejected: JobPosting {JobId} has required skill {SkillId} not found in taxonomy.", request.JobPostingId, req.SkillId);
                    return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.RequiredSkillMissing, $"Required skill {req.SkillId} not found in taxonomy.");
                }
            }

            // Validate required languages reference valid taxonomy entries
            var languageReqs = await languageRequirementRepository.GetByJobPostingIdAsync(request.JobPostingId, cancellationToken);
            foreach (var req in languageReqs.Where(r => r.Level == RequirementLevel.Required && r.ApplicationGate == ApplicationGate.Block))
            {
                if (string.IsNullOrWhiteSpace(req.LanguageCode))
                {
                    logger.LogWarning("ValidateJobPublication rejected: JobPosting {JobId} has required language with empty code.", request.JobPostingId);
                    return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.RequiredLanguageMissing, "Required language requirement must have a valid language code.");
                }
            }

            // Validate required experience references
            var experienceReqs = await experienceRequirementRepository.GetByJobPostingIdAsync(request.JobPostingId, cancellationToken);
            foreach (var req in experienceReqs.Where(r => r.Level == RequirementLevel.Required && r.ApplicationGate == ApplicationGate.Block))
            {
                if (string.IsNullOrWhiteSpace(req.Policy))
                {
                    logger.LogWarning("ValidateJobPublication rejected: JobPosting {JobId} has required experience with empty policy.", request.JobPostingId);
                    return ValidateJobPublicationResult.Fail(ValidateJobPublicationErrorCodes.RequiredExperienceMissing, "Required experience requirement must have a valid policy.");
                }
            }
        }

        logger.LogInformation(
            "JobPosting {JobId} validation passed for organisation {OrgId}.",
            request.JobPostingId, request.OrganisationId);

        return ValidateJobPublicationResult.Ok(request.JobPostingId);
    }
}