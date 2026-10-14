using System;

namespace IndiaWorks.Api.GraphQL.E07.Types;

/// <summary>
/// Input type for experience filter.
/// </summary>
public sealed record ExperienceFilterInputType
{
    public int? MinMonths { get; init; }
    public int? MaxMonths { get; init; }
    public string? Bucket { get; init; }
}