using System;
using System.Collections.Generic;
using IndiaWorks.Domain.E13;

namespace IndiaWorks.Application.Features.E13.Queue;

/// <summary>
/// Node in the job moderation queue connection.
/// </summary>
public sealed class JobModerationQueueNode
{
    public Guid JobPostingId { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public string? OrganisationName { get; set; }
    public ModerationStatus Status { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
