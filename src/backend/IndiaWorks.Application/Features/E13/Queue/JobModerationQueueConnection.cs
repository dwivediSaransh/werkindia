using System;
using System.Collections.Generic;

namespace IndiaWorks.Application.Features.E13.Queue;

/// <summary>
/// Connection for the job moderation queue.
/// </summary>
public sealed class JobModerationQueueConnection
{
    public IReadOnlyList<JobModerationQueueEdge> Edges { get; set; } = Array.Empty<JobModerationQueueEdge>();
    public PageInfoDto PageInfo { get; set; } = null!;
    public int TotalCount { get; set; }
}
