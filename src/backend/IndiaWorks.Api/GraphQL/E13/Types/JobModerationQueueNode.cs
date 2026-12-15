using System;

namespace IndiaWorks.Api.GraphQL.E13.Types;

/// <summary>
/// GraphQL node of the job moderation queue connection.
/// </summary>
public sealed record JobModerationQueueNode(
    Guid JobPostingId,
    string JobTitle,
    string? OrganisationName,
    string Status,
    string? Reason,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
