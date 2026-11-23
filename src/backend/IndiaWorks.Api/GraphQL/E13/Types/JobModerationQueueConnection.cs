using System.Collections.Generic;
using IndiaWorks.Api.GraphQL.E10.Types;

namespace IndiaWorks.Api.GraphQL.E13.Types;

/// <summary>
/// GraphQL connection of the job moderation queue.
/// </summary>
public sealed record JobModerationQueueConnection(
    IReadOnlyList<JobModerationQueueEdge> Edges,
    PageInfoDto PageInfo,
    int TotalCount);
