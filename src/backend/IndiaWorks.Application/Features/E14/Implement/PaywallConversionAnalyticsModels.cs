using System;
using System.Collections.Generic;

namespace IndiaWorks.Application.Features.E14.Implement;

public sealed record PaywallConversionQueryRequest(
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    Guid? OrganisationId = null,
    string? PlanId = null,
    string? Source = null);

public sealed record PlanConversionMetric(
    string PlanId,
    string PlanName,
    int PaywallsShown,
    int CheckoutsInitiated,
    int PaidConversions,
    double ConversionRate);

public sealed record SourceConversionMetric(
    string Source,
    int PaywallsShown,
    int CheckoutsInitiated,
    int PaidConversions,
    double ConversionRate);

public sealed record PaywallConversionQueryResult(
    int TotalPaywallsShown,
    int TotalCheckoutsInitiated,
    int TotalPaidConversions,
    double OverallConversionRate,
    double CheckoutToPaidConversionRate,
    double AverageTimeToConversionHours,
    IReadOnlyList<PlanConversionMetric> ByPlan,
    IReadOnlyList<SourceConversionMetric> BySource);
