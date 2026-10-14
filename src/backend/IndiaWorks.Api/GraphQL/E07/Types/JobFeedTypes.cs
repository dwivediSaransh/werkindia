using System;
using System.Collections.Generic;
using IndiaWorks.Domain.E07;

namespace IndiaWorks.Api.GraphQL.E07.Types;

public sealed class JobFeedConnection
{
    public IReadOnlyList<JobFeedEdge> Edges { get; init; } = Array.Empty<JobFeedEdge>();
    public JobSearchPageInfo PageInfo { get; init; } = new(false, false, null, null);
}

public sealed class JobFeedEdge
{
    public string Cursor { get; init; } = default!;
    public JobSearchReadModel Node { get; init; } = default!;
    public CandidateJobMatch? Match { get; init; }
}

public sealed class CandidateJobMatch
{
    public string Status { get; init; } = "ELIGIBLE";
    public decimal? Score { get; init; }
    public IReadOnlyList<string> HardBlocks { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> MissingFields { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Reasons { get; init; } = Array.Empty<string>();
    public bool PromotionApplied { get; init; }
}
