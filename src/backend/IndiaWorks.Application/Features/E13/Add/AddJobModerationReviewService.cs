using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E13;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E05.Implement;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E13.Add;

/// <summary>
///Adds a moderation review to a job posting: creates review records,
///records the latest decision and audit notes. Employer cannot self-approve.
/// </summary>
public sealed class AddJobModerationReviewService(
    IOrganisationMembershipRepository membershipRepository,
    IJobPostingRepository jobPostingRepository,
    IJobModerationReviewRepository moderationReviewRepository,
    ILogger<AddJobModerationReviewService> logger)
{
    public async Task<AddJobModerationReviewResult> AddReviewAsync(
        AddJobModerationReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate request fields
        if (request.CallerUserAccountId == Guid.Empty)
        {
            logger.LogWarning("AddReview rejected: CallerUserAccountId is empty.");
            return AddJobModerationReviewResult.Fail(
                AddJobModerationReviewErrorCodes.ValidationFailed,
                "CallerUserAccountId must not be empty.");
        }

        if (request.ModeratorOrganisationId == Guid.Empty)
        {
            logger.LogWarning("AddReview rejected: ModeratorOrganisationId is empty.");
            return AddJobModerationReviewResult.Fail(
                AddJobModerationReviewErrorCodes.ValidationFailed,
                "ModeratorOrganisationId must not be empty.");
        }

        if (request.JobPostingId == Guid.Empty)
        {
            logger.LogWarning("AddReview rejected: JobPostingId is empty.");
            return AddJobModerationReviewResult.Fail(
                AddJobModerationReviewErrorCodes.ValidationFailed,
                "JobPostingId must not be empty.");
        }

        // 2. Authorize: caller must be an active member of the moderator organisation
        var membership = await membershipRepository.GetAsync(
            request.ModeratorOrganisationId, request.CallerUserAccountId, cancellationToken);

        if (membership is null || membership.Status != MembershipStatus.Active)
        {
            logger.LogWarning(
                "AddReview rejected: active membership required for organisation {OrgId} by user {UserId}",
                request.ModeratorOrganisationId, request.CallerUserAccountId);
            return AddJobModerationReviewResult.Fail(
                AddJobModerationReviewErrorCodes.MembershipRequired,
                "Active organisation membership is required.");
        }

        // Authorize: caller must have a role that allows job management
        if (!membership.CanManageJobs())
        {
            logger.LogWarning(
                "AddReview rejected: caller {UserId} lacks job-management role in org {OrgId}",
                request.CallerUserAccountId, request.ModeratorOrganisationId);
            return AddJobModerationReviewResult.Fail(
                AddJobModerationReviewErrorCodes.RoleNotAllowed,
                "Caller does not have permission to manage jobs.");
        }

        // 3. Validate the target job posting exists
        var jobPosting = await jobPostingRepository.GetByIdAsync(request.JobPostingId, cancellationToken);

        if (jobPosting is null)
        {
            logger.LogWarning("AddReview rejected: JobPosting {JobId} not found.", request.JobPostingId);
            return AddJobModerationReviewResult.Fail(
                AddJobModerationReviewErrorCodes.JobPostingNotFound,
                $"Job posting {request.JobPostingId} not found.");
        }

        // 4. Employer cannot self-approve: moderator organisation must differ from job owner
        if (jobPosting.OrganisationId == request.ModeratorOrganisationId)
        {
            logger.LogWarning(
                "AddReview rejected: organisation {OrgId} cannot moderate its own job {JobId}",
                request.ModeratorOrganisationId, request.JobPostingId);
            return AddJobModerationReviewResult.Fail(
                AddJobModerationReviewErrorCodes.SelfModerationNotAllowed,
                "An employer cannot moderate its own job posting.");
        }

        // 5. Prevent duplicate review: one review per job posting
        var existingReview = await moderationReviewRepository.GetByJobPostingIdAsync(request.JobPostingId, cancellationToken);

        if (existingReview is not null)
        {
            logger.LogWarning(
                "AddReview rejected: review already exists for job {JobId}",
                request.JobPostingId);
            return AddJobModerationReviewResult.Fail(
                AddJobModerationReviewErrorCodes.ReviewAlreadyExists,
                $"A moderation review already exists for job posting {request.JobPostingId}.");
        }

        // 6. Validate reason is provided for the decision (audit note)
        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            logger.LogWarning("AddReview rejected: Reason is required for audit notes.");
            return AddJobModerationReviewResult.Fail(
                AddJobModerationReviewErrorCodes.ReasonRequired,
                "Reason is required for the moderation decision.");
        }

        // 7. Create the review record
        var review = JobModerationReview.Create(request.JobPostingId);

        // Apply the decision (latest decision + audit note)
        switch (request.Status)
        {
            case ModerationStatus.Approved:
                review.Approve(request.Reason);
                break;
            case ModerationStatus.Rejected:
                review.Reject(request.Reason);
                break;
            case ModerationStatus.Suspended:
                review.Suspend(request.Reason);
                break;
            default:
                logger.LogWarning("AddReview rejected: invalid moderation status {Status}.", request.Status);
                return AddJobModerationReviewResult.Fail(
                    AddJobModerationReviewErrorCodes.ValidationFailed,
                    $"Invalid moderation status: {request.Status}.");
        }

        // 8. Persist transactionally
        await moderationReviewRepository.AddAsync(review, cancellationToken);
        await moderationReviewRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Moderation review {ReviewId} created for job {JobId} by organisation {OrgId} with status {Status}",
            review.Id, request.JobPostingId, request.ModeratorOrganisationId, request.Status);

        return AddJobModerationReviewResult.Ok(review.Id, request.JobPostingId, request.Status);
    }
}