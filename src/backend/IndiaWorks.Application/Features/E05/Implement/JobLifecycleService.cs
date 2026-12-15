using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E13.Add;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E05;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
/// Orchestrates publish/pause/resume/close job lifecycle actions.
/// Publish checks job validation, membership, active-job entitlement and moderation decision policy.
/// </summary>
public sealed class JobLifecycleService(
    IOrganisationMembershipRepository membershipRepository,
    IJobPostingRepository jobPostingRepository,
    IJobPublicationEventRepository jobPublicationEventRepository,
    IJobModerationReviewRepository moderationReviewRepository,
    ValidateJobPublicationService validationService,
    EntitlementEvaluator entitlementEvaluator,
    ILogger<JobLifecycleService> logger)
{
    public async Task<JobLifecycleResult> PublishAsync(
        JobLifecycleRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate request fields
        if (request.JobPostingId == Guid.Empty)
        {
            logger.LogWarning("Publish rejected: JobPostingId is empty.");
            return JobLifecycleResult.Fail(JobLifecycleErrorCodes.ValidationFailed, "JobPostingId must not be empty.");
        }

        if (request.OrganisationId == Guid.Empty)
        {
            logger.LogWarning("Publish rejected: OrganisationId is empty.");
            return JobLifecycleResult.Fail(JobLifecycleErrorCodes.ValidationFailed, "OrganisationId must not be empty.");
        }

        if (request.CallerUserAccountId == Guid.Empty)
        {
            logger.LogWarning("Publish rejected: CallerUserAccountId is empty.");
            return JobLifecycleResult.Fail(JobLifecycleErrorCodes.ValidationFailed, "CallerUserAccountId must not be empty.");
        }

        // 2. Authorize: caller must be an active member with job-management role
        var membership = await membershipRepository.GetAsync(
            request.OrganisationId, request.CallerUserAccountId, cancellationToken);

        if (membership is null || membership.Status != MembershipStatus.Active)
        {
            logger.LogWarning(
                "Publish rejected: active membership required for organisation {OrgId} by user {UserId}",
                request.OrganisationId, request.CallerUserAccountId);
            return JobLifecycleResult.Fail(JobLifecycleErrorCodes.MembershipRequired, "Active organisation membership is required.");
        }

        if (!membership.CanManageJobs())
        {
            logger.LogWarning(
                "Publish rejected: caller {UserId} lacks job-management role in org {OrgId}",
                request.CallerUserAccountId, request.OrganisationId);
            return JobLifecycleResult.Fail(JobLifecycleErrorCodes.RoleNotAllowed, "Caller does not have permission to manage jobs.");
        }

        // 3. Run publication validation (IW8-094)
        var validationResult = await validationService.ValidateAsync(
            new ValidateJobPublicationRequest(request.JobPostingId, request.OrganisationId, request.CallerUserAccountId),
            cancellationToken);

        if (!validationResult.IsSuccess)
        {
            logger.LogWarning(
                "Publish rejected: validation failed for JobPosting {JobId} with code {ErrorCode}",
                request.JobPostingId, validationResult.ErrorCode);
            return JobLifecycleResult.Fail(
                validationResult.ErrorCode ?? JobLifecycleErrorCodes.ValidationFailed,
                validationResult.ErrorMessage ?? "Job publication validation failed.");
        }

        // 4. Check active-job entitlement (IW8-064)
        var entitlementResult = await entitlementEvaluator.EvaluateAsync(
            new EvaluateEntitlementRequest(request.OrganisationId, "JOB_SLOTS"),
            cancellationToken);

        if (!entitlementResult.IsSuccess)
        {
            logger.LogWarning(
                "Publish rejected: entitlement denied for organisation {OrgId} with code {ErrorCode}",
                request.OrganisationId, entitlementResult.ErrorCode);
            return JobLifecycleResult.Fail(
                JobLifecycleErrorCodes.EntitlementDenied,
                entitlementResult.ErrorMessage ?? "Active job entitlement denied.");
        }

        // 5. Check moderation policy (IW8-108)
        var moderationReview = await moderationReviewRepository.GetByJobPostingIdAsync(
            request.JobPostingId, cancellationToken);

        if (moderationReview is not null && moderationReview.Status != Domain.E13.ModerationStatus.Approved)
        {
            logger.LogWarning(
                "Publish rejected: moderation review for JobPosting {JobId} is not approved (status {Status})",
                request.JobPostingId, moderationReview.Status);
            return JobLifecycleResult.Fail(
                JobLifecycleErrorCodes.ModerationNotApproved,
                "Job posting has not been approved by moderation.");
        }

        // 6. Load the job posting and execute state transition
        var jobPosting = await jobPostingRepository.GetByIdAsync(request.JobPostingId, cancellationToken);

        if (jobPosting is null)
        {
            logger.LogWarning("Publish rejected: JobPosting {JobId} not found.", request.JobPostingId);
            return JobLifecycleResult.Fail(JobLifecycleErrorCodes.JobPostingNotFound, $"Job posting {request.JobPostingId} not found.");
        }

        // 7. Execute publish
        if (jobPosting.Status == DraftStatus.Draft) jobPosting.Submit();
        jobPosting.Publish();

        // 8. Record publication event (IW8-109)
        var publicationEvent = JobPublicationEvent.Create(request.JobPostingId, JobPublicationEventType.Publish);
        await jobPublicationEventRepository.AddAsync(publicationEvent, cancellationToken);
        await jobPublicationEventRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "JobPosting {JobId} published by organisation {OrgId}. Entitlement remaining: {Remaining}",
            request.JobPostingId, request.OrganisationId, entitlementResult.Remaining);

        return JobLifecycleResult.Ok(request.JobPostingId, jobPosting.Status, JobPublicationEventType.Publish);
    }

    public async Task<JobLifecycleResult> PauseAsync(
        JobLifecycleRequest request,
        CancellationToken cancellationToken = default)
    {
        var transitionResult = await ExecuteTransitionAsync(
            request, JobPublicationEventType.Pause, cancellationToken);

        return transitionResult;
    }

    public async Task<JobLifecycleResult> ResumeAsync(
        JobLifecycleRequest request,
        CancellationToken cancellationToken = default)
    {
        return await ExecuteTransitionAsync(
            request, JobPublicationEventType.Resume, cancellationToken);
    }

    public async Task<JobLifecycleResult> CloseAsync(
        JobLifecycleRequest request,
        CancellationToken cancellationToken = default)
    {
        return await ExecuteTransitionAsync(
            request, JobPublicationEventType.Close, cancellationToken);
    }

    public async Task<JobLifecycleResult> MarkFilledAsync(
        JobLifecycleRequest request,
        CancellationToken cancellationToken = default)
    {
        return await ExecuteTransitionAsync(
            request, JobPublicationEventType.Fill, cancellationToken);
    }

    private async Task<JobLifecycleResult> ExecuteTransitionAsync(
        JobLifecycleRequest request,
        JobPublicationEventType eventType,
        CancellationToken cancellationToken)
    {
        // 1. Validate request fields
        if (request.JobPostingId == Guid.Empty)
        {
            logger.LogWarning("{EventType} rejected: JobPostingId is empty.", eventType);
            return JobLifecycleResult.Fail(JobLifecycleErrorCodes.ValidationFailed, "JobPostingId must not be empty.");
        }

        if (request.OrganisationId == Guid.Empty)
        {
            logger.LogWarning("{EventType} rejected: OrganisationId is empty.", eventType);
            return JobLifecycleResult.Fail(JobLifecycleErrorCodes.ValidationFailed, "OrganisationId must not be empty.");
        }

        if (request.CallerUserAccountId == Guid.Empty)
        {
            logger.LogWarning("{EventType} rejected: CallerUserAccountId is empty.", eventType);
            return JobLifecycleResult.Fail(JobLifecycleErrorCodes.ValidationFailed, "CallerUserAccountId must not be empty.");
        }

        // 2. Authorize
        var membership = await membershipRepository.GetAsync(
            request.OrganisationId, request.CallerUserAccountId, cancellationToken);

        if (membership is null || membership.Status != MembershipStatus.Active)
        {
            logger.LogWarning(
                "{EventType} rejected: active membership required for organisation {OrgId} by user {UserId}",
                eventType, request.OrganisationId, request.CallerUserAccountId);
            return JobLifecycleResult.Fail(JobLifecycleErrorCodes.MembershipRequired, "Active organisation membership is required.");
        }

        if (!membership.CanManageJobs())
        {
            logger.LogWarning(
                "{EventType} rejected: caller {UserId} lacks job-management role in org {OrgId}",
                eventType, request.CallerUserAccountId, request.OrganisationId);
            return JobLifecycleResult.Fail(JobLifecycleErrorCodes.RoleNotAllowed, "Caller does not have permission to manage jobs.");
        }

        // 3. Load job posting
        var jobPosting = await jobPostingRepository.GetByIdAsync(request.JobPostingId, cancellationToken);

        if (jobPosting is null)
        {
            logger.LogWarning("{EventType} rejected: JobPosting {JobId} not found.", eventType, request.JobPostingId);
            return JobLifecycleResult.Fail(JobLifecycleErrorCodes.JobPostingNotFound, $"Job posting {request.JobPostingId} not found.");
        }

        // 4. Verify ownership
        if (jobPosting.OrganisationId != request.OrganisationId)
        {
            logger.LogWarning(
                "{EventType} rejected: JobPosting {JobId} does not belong to Organisation {OrgId}.",
                eventType, request.JobPostingId, request.OrganisationId);
            return JobLifecycleResult.Fail(JobLifecycleErrorCodes.ValidationFailed, "Job posting does not belong to the specified organisation.");
        }

        // 5. Validate state transition
        switch (eventType)
        {
            case JobPublicationEventType.Pause:
                if (jobPosting.Status != DraftStatus.Published)
                {
                    logger.LogWarning(
                        "Pause rejected: JobPosting {JobId} is in {Status} state.",
                        request.JobPostingId, jobPosting.Status);
                    return JobLifecycleResult.Fail(
                        JobLifecycleErrorCodes.InvalidStateTransition,
                        $"Cannot pause a job in {jobPosting.Status} state. Only published jobs can be paused.");
                }
                jobPosting.Pause();
                break;

            case JobPublicationEventType.Resume:
                if (jobPosting.Status != DraftStatus.Paused)
                {
                    logger.LogWarning(
                        "Resume rejected: JobPosting {JobId} is in {Status} state.",
                        request.JobPostingId, jobPosting.Status);
                    return JobLifecycleResult.Fail(
                        JobLifecycleErrorCodes.InvalidStateTransition,
                        $"Cannot resume a job in {jobPosting.Status} state. Only paused jobs can be resumed.");
                }
                jobPosting.Resume();
                break;

            case JobPublicationEventType.Close:
                if (jobPosting.Status == DraftStatus.Closed || jobPosting.Status == DraftStatus.Cancelled)
                {
                    logger.LogWarning(
                        "Close rejected: JobPosting {JobId} is already in {Status} state.",
                        request.JobPostingId, jobPosting.Status);
                    return JobLifecycleResult.Fail(
                        JobLifecycleErrorCodes.InvalidStateTransition,
                        $"Cannot close a job in {jobPosting.Status} state.");
                }
                jobPosting.Close();
                break;

            case JobPublicationEventType.Fill:
                if (jobPosting.Status != DraftStatus.Published)
                {
                    logger.LogWarning(
                        "Fill rejected: JobPosting {JobId} is in {Status} state.",
                        request.JobPostingId, jobPosting.Status);
                    return JobLifecycleResult.Fail(
                        JobLifecycleErrorCodes.InvalidStateTransition,
                        $"Cannot mark filled a job in {jobPosting.Status} state. Only published jobs can be marked filled.");
                }
                jobPosting.Fill();
                break;

            default:
                return JobLifecycleResult.Fail(
                    JobLifecycleErrorCodes.ValidationFailed,
                    $"Unsupported lifecycle event type: {eventType}.");
        }

        // 6. Record event
        var publicationEvent = JobPublicationEvent.Create(request.JobPostingId, eventType);
        await jobPublicationEventRepository.AddAsync(publicationEvent, cancellationToken);
        await jobPublicationEventRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "JobPosting {JobId} transitioned to {Status} via {EventType} for organisation {OrgId}.",
            request.JobPostingId, jobPosting.Status, eventType, request.OrganisationId);

        return JobLifecycleResult.Ok(request.JobPostingId, jobPosting.Status, eventType);
    }
}
