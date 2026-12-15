using System;

namespace IndiaWorks.Application.Features.E13.Queue;

/// <summary>
/// Input for applying a moderation decision to a review.
/// </summary>
public sealed record JobModerationDecisionInput(
    Guid JobPostingId,
    string Decision,
    string? Reason = null,
    Guid? CallerUserAccountId = null,
    Guid? OrganisationId = null,
    string? CorrelationId = null);
