namespace IndiaWorks.Domain.E05;

/// <summary>
/// Lifecycle status for a job posting draft.
/// </summary>
public enum DraftStatus
{
    Draft,
    Submitted,
    UnderReview,
    Published,
    Closed,
    Cancelled,
    Expired,
    Paused
}