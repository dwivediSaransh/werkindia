namespace IndiaWorks.Domain.E13;

/// <summary>
/// Moderation state of a marketplace report (job posting, organisation, or candidate).
/// Tracks the report from submission through review to resolution.
/// </summary>
public enum MarketplaceReportStatus
{
    Submitted,
    Open,
    UnderReview,
    Resolved,
    Dismissed
}
