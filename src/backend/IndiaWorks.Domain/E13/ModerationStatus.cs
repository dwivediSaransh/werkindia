namespace IndiaWorks.Domain.E13;

/// <summary>
/// Moderation review status for a job posting.
/// Separate from job lifecycle; tracks moderation decisions.
/// </summary>
public enum ModerationStatus
{
    Pending,
    Approved,
    Rejected,
    Suspended
}