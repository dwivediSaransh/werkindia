using IndiaWorks.Domain.E13;

namespace IndiaWorks.Application.Features.E13.Add;

/// <summary>
///Result of adding a moderation review.
/// </summary>
public sealed record AddJobModerationReviewResult(
    bool IsSuccess,
    Guid? ReviewId,
    Guid? JobPostingId,
    ModerationStatus? Status,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static AddJobModerationReviewResult Ok(
        Guid reviewId,
        Guid jobPostingId,
        ModerationStatus status) =>
        new(true, reviewId, jobPostingId, status);

    public static AddJobModerationReviewResult Fail(
        string errorCode,
        string errorMessage,
        Guid? reviewId = null,
        Guid? jobPostingId = null,
        ModerationStatus? status = null) =>
        new(false, reviewId, jobPostingId, status, errorCode, errorMessage);
}