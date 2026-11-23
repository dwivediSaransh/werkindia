using System;

namespace IndiaWorks.Api.GraphQL.E04.Types;

/// <summary>
/// Input type for creating a checkout session.
/// </summary>
public sealed record CreateCheckoutSessionInputType
{
    public Guid OrganisationId { get; init; }
    public string PlanCode { get; init; } = string.Empty;
    public string? SuccessUrl { get; init; }
    public string? CancelUrl { get; init; }
}