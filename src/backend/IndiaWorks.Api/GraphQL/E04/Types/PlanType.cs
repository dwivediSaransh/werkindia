using System;
using IndiaWorks.Domain.E04;

namespace IndiaWorks.Api.GraphQL.E04.Types;

/// <summary>
/// Type representing a subscription plan.
/// </summary>
public sealed record PlanType
{
    public decimal? MonthlyAmount { get; init; }
    public decimal? YearlyAmount { get; init; }
    public string Currency { get; init; } = "INR";
    public int? FreeTrialDays { get; init; }
    public Guid Id { get; init; }
    public string Code { get; init; } = default!;
    public string Name { get; init; } = default!;
    public string? Description { get; init; }
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
}