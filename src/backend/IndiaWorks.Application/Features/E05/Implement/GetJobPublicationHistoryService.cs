using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E05;
using IndiaWorks.Application.Features.E02.Implement;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
/// Retrieves the publication history for a job posting.
/// Authorizes that the caller is an active member with job-management role.
/// </summary>
public sealed class GetJobPublicationHistoryService(
    IOrganisationRepository organisationRepository,
    IOrganisationMembershipRepository membershipRepository,
    IJobPostingRepository jobPostingRepository,
    IJobPublicationEventRepository jobPublicationEventRepository,
    ILogger<GetJobPublicationHistoryService> logger)
{
    public async Task<GetJobPublicationHistoryResult> GetHistoryAsync(
        GetJobPublicationHistoryRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate request fields
        if (request.JobPostingId == Guid.Empty)
        {
            logger.LogWarning("GetJobPublicationHistory rejected: JobPostingId is empty.");
            return GetJobPublicationHistoryResult.Fail(
                GetJobPublicationHistoryErrorCodes.ValidationFailed,
                "JobPostingId must not be empty.");
        }

        if (request.OrganisationId == Guid.Empty)
        {
            logger.LogWarning("GetJobPublicationHistory rejected: OrganisationId is empty.");
            return GetJobPublicationHistoryResult.Fail(
                GetJobPublicationHistoryErrorCodes.ValidationFailed,
                "OrganisationId must not be empty.");
        }

        if (request.CallerUserAccountId == Guid.Empty)
        {
            logger.LogWarning("GetJobPublicationHistory rejected: CallerUserAccountId is empty.");
            return GetJobPublicationHistoryResult.Fail(
                GetJobPublicationHistoryErrorCodes.ValidationFailed,
                "CallerUserAccountId must not be empty.");
        }

        // 2. Authorize: caller must be an active member of the organisation
        var membership = await membershipRepository.GetAsync(
            request.OrganisationId, request.CallerUserAccountId, cancellationToken);

        if (membership is null || membership.Status != MembershipStatus.Active)
        {
            logger.LogWarning(
                "GetJobPublicationHistory rejected: active membership required for organisation {OrgId} by user {UserId}",
                request.OrganisationId, request.CallerUserAccountId);
            return GetJobPublicationHistoryResult.Fail(
                GetJobPublicationHistoryErrorCodes.MembershipRequired,
                "Active organisation membership is required.");
        }

        if (!membership.CanManageJobs())
        {
            logger.LogWarning(
                "GetJobPublicationHistory rejected: caller {UserId} lacks job-management role in org {OrgId}",
                request.CallerUserAccountId, request.OrganisationId);
            return GetJobPublicationHistoryResult.Fail(
                GetJobPublicationHistoryErrorCodes.RoleNotAllowed,
                "Caller does not have permission to manage jobs.");
        }

        // 3. Verify organisation exists
        var organisation = await organisationRepository.GetByIdAsync(request.OrganisationId, cancellationToken);

        if (organisation is null)
        {
            logger.LogWarning("GetJobPublicationHistory rejected: Organisation {OrgId} not found.", request.OrganisationId);
            return GetJobPublicationHistoryResult.Fail(
                GetJobPublicationHistoryErrorCodes.ValidationFailed,
                $"Organisation {request.OrganisationId} not found.");
        }

        // 4. Load the job posting
        var jobPosting = await jobPostingRepository.GetByIdAsync(request.JobPostingId, cancellationToken);

        if (jobPosting is null)
        {
            logger.LogWarning("GetJobPublicationHistory rejected: JobPosting {JobId} not found.", request.JobPostingId);
            return GetJobPublicationHistoryResult.Fail(
                GetJobPublicationHistoryErrorCodes.JobPostingNotFound,
                $"Job posting {request.JobPostingId} not found.",
                request.JobPostingId);
        }

        // 5. Verify ownership
        if (jobPosting.OrganisationId != request.OrganisationId)
        {
            logger.LogWarning(
                "GetJobPublicationHistory rejected: JobPosting {JobId} does not belong to Organisation {OrgId}.",
                request.JobPostingId, request.OrganisationId);
            return GetJobPublicationHistoryResult.Fail(
                GetJobPublicationHistoryErrorCodes.ValidationFailed,
                "Job posting does not belong to the specified organisation.",
                request.JobPostingId);
        }

        // 6. Retrieve history
        var events = await jobPublicationEventRepository.GetByJobPostingIdAsync(
            request.JobPostingId, cancellationToken);

        var history = events
            .OrderBy(e => e.OccurredOn)
            .Select(e => new JobPublicationHistoryEntry(e.Id, e.JobPostingId, e.EventType, e.OccurredOn))
            .ToList();

        logger.LogInformation(
            "Retrieved {Count} publication events for JobPosting {JobId}.",
            history.Count, request.JobPostingId);

        return GetJobPublicationHistoryResult.Ok(request.JobPostingId, history);
    }
}
