using IndiaWorks.Domain.E13;

namespace IndiaWorks.Application.Features.E13.Add;

/// <summary>
/// Request for adding a moderation review to a job posting.
/// </summary>
/// <param name="CallerUserAccountId">User account performing the moderation action.</param>
/// <param name="ModeratorOrganisationId">Organisation of the moderator (must differ from job owner).</param>
/// <param name="JobPostingId">Target job posting to review.</param>
/// <param name="Status">Moderation decision: Approved, Rejected, or Suspended.</param>
/// <param name="Reason">Audit note explaining the decision.</param>
public sealed record AddJobModerationReviewRequest(
    Guid CallerUserAccountId,
    Guid ModeratorOrganisationId,
    Guid JobPostingId,
    ModerationStatus Status,
    string? Reason = null);