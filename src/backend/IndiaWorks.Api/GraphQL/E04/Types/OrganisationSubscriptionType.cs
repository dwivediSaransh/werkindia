using System;
using IndiaWorks.Domain.E04;

namespace IndiaWorks.Api.GraphQL.E04.Types;

/// <summary>
/// Type representing the organisation's subscription.
/// </summary>
public sealed record OrganisationSubscriptionType
{
    public Guid Id { get; init; }
    public Guid PlanId { get; init; }
    public string PlanCode { get; init; } = default!;
    public string PlanName { get; init; } = default!;
    public SubscriptionStatusType Status { get; init; }
    public DateTime CurrentPeriodStart { get; init; }
    public DateTime CurrentPeriodEnd { get; init; }
    public bool CancelAtPeriodEnd { get; init; }
    public DateTime CreatedAt { get; init; }
}