using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E13.Add;
using IndiaWorks.Application.Features.E13.Create;
using IndiaWorks.Domain.E13;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E13.Queue;

/// <summary>
/// Application service for the job moderation queue (IW8-249).
/// Lists pending reviews and applies approve/reject/suspend decisions with a reason.
/// Reuses the IW8-108 review domain model and audit/authorization contracts from IW8-248.
/// </summary>
public sealed class JobModerationQueueService
{
    private readonly IJobModerationReviewRepository _reviewRepository;
    private readonly IAdminAuthorizationPolicy _adminPolicy;
    private readonly IAdminAuditStore _auditStore;
    private readonly ILogger<JobModerationQueueService> _logger;

    public JobModerationQueueService(
        IJobModerationReviewRepository reviewRepository,
        IAdminAuthorizationPolicy adminPolicy,
        IAdminAuditStore auditStore,
        ILogger<JobModerationQueueService> logger)
    {
        _reviewRepository = reviewRepository ?? throw new ArgumentNullException(nameof(reviewRepository));
        _adminPolicy = adminPolicy ?? throw new ArgumentNullException(nameof(adminPolicy));
        _auditStore = auditStore ?? throw new ArgumentNullException(nameof(auditStore));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Lists pending job moderation reviews with pagination.
    /// </summary>
    public async Task<JobModerationQueueConnection> GetPendingReviewsAsync(
        int first = 20,
        string? after = null,
        CancellationToken ct = default)
    {
        var reviews = await _reviewRepository.GetPendingReviewsAsync(first, after, ct);

        var nodes = reviews.Select(r => new JobModerationQueueNode
        {
            JobPostingId = r.JobPostingId,
            JobTitle = r.JobPosting?.Title ?? "Unknown job posting",
            OrganisationName = r.JobPosting?.Organisation?.LegalName ?? r.JobPosting?.Organisation?.TradeName ?? string.Empty,
            Status = r.Status,
            Reason = r.Reason,
            CreatedAt = r.CreatedAt,
            UpdatedAt = r.UpdatedAt
        }).ToList();

        var edges = nodes.Select(n => new JobModerationQueueEdge
        {
            Cursor = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(n.JobPostingId.ToString())),
            Node = n
        }).ToList();

        return new JobModerationQueueConnection
        {
            Edges = edges,
            PageInfo = new PageInfoDto(
                reviews.Count < first,
                false,
                nodes.Count > 0 ? nodes[0].JobPostingId.ToString() : null,
                nodes.Count > 0 ? nodes[nodes.Count - 1].JobPostingId.ToString() : null),
            TotalCount = reviews.Count
        };
    }

    /// <summary>
    /// Applies a moderation decision (Approve/Reject/Suspend) to an existing review.
    /// Authorizes the admin actor via IW8-248 policy; records audit; persists state.
    /// </summary>
    public async Task<JobModerationDecisionResult> ApplyDecisionAsync(
        JobModerationDecisionInput input,
        CancellationToken ct = default)
    {
        // 1. Validate request fields
        if (input.JobPostingId == Guid.Empty)
        {
            _logger.LogWarning("ApplyDecision rejected: JobPostingId is empty.");
            return JobModerationDecisionResult.Fail(
                AddJobModerationReviewErrorCodes.ValidationFailed,
                "JobPostingId must not be empty.");
        }

        if (string.IsNullOrWhiteSpace(input.Decision))
        {
            _logger.LogWarning("ApplyDecision rejected: Decision is empty.");
            return JobModerationDecisionResult.Fail(
                AddJobModerationReviewErrorCodes.ValidationFailed,
                "Decision must not be empty.");
        }

        var decision = input.Decision.Trim().ToLowerInvariant();
        if (!IsValidDecision(decision))
        {
            _logger.LogWarning("ApplyDecision rejected: Invalid decision {Decision}.", input.Decision);
            return JobModerationDecisionResult.Fail(
                AddJobModerationReviewErrorCodes.ValidationFailed,
                "Invalid decision: must be Approve, Reject, or Suspend.");
        }

        // 2. Authorize admin actor via IW8-248 policy
        if (!input.CallerUserAccountId.HasValue || input.CallerUserAccountId.Value == Guid.Empty)
        {
            _logger.LogWarning("ApplyDecision rejected: CallerUserAccountId is empty.");
            return JobModerationDecisionResult.Fail(
                AddJobModerationReviewErrorCodes.ValidationFailed,
                "CallerUserAccountId must not be empty.");
        }

        var auth = await _adminPolicy.AuthorizeAsync(
            new AdminAuthorizationContext(
                input.CallerUserAccountId.GetValueOrDefault(),
                input.OrganisationId, input.CorrelationId),
            ct);

        if (!auth.IsAuthorized)
        {
            _logger.LogWarning(
                "ApplyDecision rejected: user {UserId} lacks ADMIN role in org {OrgId}: {ErrorCode} {Reason}",
                MaskUserId(input.CallerUserAccountId.GetValueOrDefault()),
                MaskGuid(input.OrganisationId.GetValueOrDefault()),
                auth.ErrorCode,
                auth.Reason);

            await _auditStore.RecordAsync(
                AdminAuditRecord.FailAttempt(
                    action: nameof(JobModerationQueueService) + "." + nameof(ApplyDecisionAsync),
                    actorUserAccountId: input.CallerUserAccountId.Value,
                    organisationId: input.OrganisationId,
                    reason: input.Reason,
                    correlationId: input.CorrelationId,
                    outcome: "Failure",
                    errorCode: auth.ErrorCode,
                    errorMessage: auth.Reason),
                ct);

            return JobModerationDecisionResult.Fail(
                auth.ErrorCode ?? AddJobModerationReviewErrorCodes.MembershipRequired,
                auth.Reason ?? string.Empty);
        }

        // 3. Load the existing review
        var review = await _reviewRepository.GetByJobPostingIdAsync(input.JobPostingId, ct);
        if (review is null)
        {
            _logger.LogWarning("ApplyDecision rejected: no review found for job {JobId}.", input.JobPostingId);
            return JobModerationDecisionResult.Fail(
                AddJobModerationReviewErrorCodes.JobPostingNotFound,
                "No review found for the specified job posting.");
        }

        // 4. Apply the decision domain method
        try
        {
            switch (decision)
            {
                case "approve":
                    review.Approve(input.Reason);
                    break;
                case "reject":
                    if (string.IsNullOrWhiteSpace(input.Reason))
                    {
                        _logger.LogWarning("ApplyDecision rejected: Reason is required for reject.");
                        return JobModerationDecisionResult.Fail(
                            AddJobModerationReviewErrorCodes.ReasonRequired,
                            "Reason is required for the reject decision.");
                    }
                    review.Reject(input.Reason);
                    break;
                case "suspend":
                    if (string.IsNullOrWhiteSpace(input.Reason))
                    {
                        _logger.LogWarning("ApplyDecision rejected: Reason is required for suspend.");
                        return JobModerationDecisionResult.Fail(
                            AddJobModerationReviewErrorCodes.ReasonRequired,
                            "Reason is required for the suspend decision.");
                    }

                    review.Suspend(input.Reason);
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "ApplyDecision failed for job {JobId}.", input.JobPostingId);
            return JobModerationDecisionResult.Fail("EXECUTION_FAILED", "Decision application failed.");
        }

        // 5. Persist state transactionally
        await _reviewRepository.SaveChangesAsync(ct);

        // 6. Record audit entry
        await _auditStore.RecordAsync(
            AdminAuditRecord.SuccessAttempt(
                action: nameof(JobModerationQueueService) + "." + nameof(ApplyDecisionAsync),
                actorUserAccountId: input.CallerUserAccountId.Value,
                organisationId: input.OrganisationId,
                reason: input.Reason,
                correlationId: input.CorrelationId),
            ct);

        _logger.LogInformation(
            "ApplyDecision executed for job {JobId} with status {Status} by user {UserId}",
            input.JobPostingId, review.Status,            MaskUserId(input.CallerUserAccountId.Value));

        return JobModerationDecisionResult.Ok(
            review.Id, input.JobPostingId, review.Status, review.Reason);
    }

    private static bool IsValidDecision(string decision) =>
        decision.Equals("approve", StringComparison.OrdinalIgnoreCase) ||
        decision.Equals("reject", StringComparison.OrdinalIgnoreCase) ||
        decision.Equals("suspend", StringComparison.OrdinalIgnoreCase);

    private static string MaskUserId(Guid userId) => userId.ToString("N")[..8] + "…";

    private static string? MaskGuid(Guid guid) => guid.ToString("N")[..8] + "…";
}
