using System;

namespace IndiaWorks.Api.GraphQL.E07.Types;

/// <summary>
/// Input type for job location filter.
/// </summary>
public sealed record JobLocationFilterInputType
{
    public IReadOnlyList<Guid>? GeographyIds { get; init; }
    public decimal? Latitude { get; init; }
    public decimal? Longitude { get; init; }
    public decimal? RadiusKm { get; init; }
}