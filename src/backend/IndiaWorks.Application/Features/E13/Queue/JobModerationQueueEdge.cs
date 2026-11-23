using System;
using System.Collections.Generic;

namespace IndiaWorks.Application.Features.E13.Queue;

/// <summary>
/// Edge in the job moderation queue connection.
/// </summary>
public sealed class JobModerationQueueEdge
{
    public string Cursor { get; set; } = string.Empty;
    public JobModerationQueueNode Node { get; set; } = null!;
}
