using System;

namespace IndiaWorks.Api.GraphQL.E04.Types;

/// <summary>
/// Input type for changing the organisation's subscription plan.
/// </summary>
public sealed record ChangePlanInputType
{
    public Guid OrganisationId { get; init; }
    public Guid NewPlanId { get; init; }
}