using System;
using IndiaWorks.Domain.E13;

namespace IndiaWorks.Application.Features.E13.Queue;

/// <summary>
/// Result of applying a moderation decision.
/// </summary>
public sealed record JobModerationDecisionResult(
    bool Success,
    Guid? ReviewId,
    Guid? JobPostingId,
    ModerationStatus? Status,
    string? Reason,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static JobModerationDecisionResult Ok(Guid reviewId, Guid jobPostingId, ModerationStatus status, string? reason = null) =>
        new(true, reviewId, jobPostingId, status, reason);

    public static JobModerationDecisionResult Fail(string errorCode, string errorMessage, Guid? reviewId = null, Guid? jobPostingId = null, ModerationStatus? status = null, string? reason = null) =>
        new(false, reviewId, jobPostingId, status, reason, errorCode, errorMessage);
}
