using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E04;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E14.Implement;

/// <summary>
/// Implements paywall conversion analytics query service (IW8-257).
/// Tracks PAYWALL_SHOWN -> checkout -> paid subscription/add-on conversion by plan/source.
/// Enforces candidate privacy: no candidate PII or raw identity data is exposed or stored.
/// </summary>
public sealed class PaywallConversionAnalyticsService
{
    private readonly IPaywallConversionAnalyticsRepository _repository;
    private readonly ILogger<PaywallConversionAnalyticsService> _logger;

    public PaywallConversionAnalyticsService(
        IPaywallConversionAnalyticsRepository repository,
        ILogger<PaywallConversionAnalyticsService> logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<PaywallConversionQueryResult> ExecuteQueryAsync(
        PaywallConversionQueryRequest request,
        CancellationToken ct = default)
    {
        _logger.LogInformation(
            "Executing paywall conversion analytics query from {FromUtc} to {ToUtc} for org {OrgId}",
            request.FromUtc,
            request.ToUtc,
            request.OrganisationId.HasValue ? MaskGuid(request.OrganisationId.Value) : "All");

        var paywallEvents = await _repository.GetPaywallEventsAsync(
            request.FromUtc, request.ToUtc, request.OrganisationId, ct);

        var subscriptions = await _repository.GetSubscriptionsAsync(
            request.FromUtc, request.ToUtc, request.OrganisationId, ct);

        var checkouts = await _repository.GetCheckoutEventsAsync(
            request.FromUtc, request.ToUtc, ct);

        if (!string.IsNullOrWhiteSpace(request.Source))
        {
            paywallEvents = paywallEvents
                .Where(e => string.Equals(e.JobContext, request.Source, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        var totalPaywalls = paywallEvents.Count;

        var orgsWithPaywall = paywallEvents.Select(e => e.OrganisationId).ToHashSet();

        var convertedSubscriptions = subscriptions
            .Where(s => orgsWithPaywall.Contains(s.OrganisationId) || !request.OrganisationId.HasValue)
            .ToList();

        var totalCheckouts = checkouts.Count;
        var totalPaid = convertedSubscriptions.Count;

        var overallRate = totalPaywalls > 0
            ? Math.Round((double)totalPaid / totalPaywalls, 4)
            : 0.0;

        var checkoutToPaidRate = totalCheckouts > 0
            ? Math.Round((double)totalPaid / totalCheckouts, 4)
            : (totalPaid > 0 ? 1.0 : 0.0);

        var timeDiffs = new List<double>();
        var paywallsByOrg = paywallEvents
            .GroupBy(e => e.OrganisationId)
            .ToDictionary(g => g.Key, g => g.Min(e => e.CreatedAt));

        foreach (var sub in convertedSubscriptions)
        {
            if (paywallsByOrg.TryGetValue(sub.OrganisationId, out var paywallTime) && sub.CreatedAt >= paywallTime)
            {
                timeDiffs.Add((sub.CreatedAt - paywallTime).TotalHours);
            }
        }

        var avgHours = timeDiffs.Count > 0 ? Math.Round(timeDiffs.Average(), 2) : 0.0;

        // Group by Plan
        var byPlan = convertedSubscriptions
            .GroupBy(s => s.PlanId.ToString())
            .Select(g =>
            {
                var planPaid = g.Count();
                var planRate = totalPaywalls > 0 ? Math.Round((double)planPaid / totalPaywalls, 4) : 0.0;
                return new PlanConversionMetric(
                    PlanId: g.Key,
                    PlanName: $"Plan-{g.Key[..8]}",
                    PaywallsShown: totalPaywalls,
                    CheckoutsInitiated: totalCheckouts,
                    PaidConversions: planPaid,
                    ConversionRate: planRate);
            })
            .OrderByDescending(p => p.PaidConversions)
            .ToList();

        // Group by Source (JobContext)
        var bySource = paywallEvents
            .GroupBy(e => string.IsNullOrWhiteSpace(e.JobContext) ? "Unknown" : e.JobContext)
            .Select(g =>
            {
                var sourcePaywalls = g.Count();
                var sourceOrgs = g.Select(e => e.OrganisationId).ToHashSet();
                var sourcePaid = convertedSubscriptions.Count(s => sourceOrgs.Contains(s.OrganisationId));
                var sourceRate = sourcePaywalls > 0 ? Math.Round((double)sourcePaid / sourcePaywalls, 4) : 0.0;
                return new SourceConversionMetric(
                    Source: g.Key,
                    PaywallsShown: sourcePaywalls,
                    CheckoutsInitiated: totalCheckouts,
                    PaidConversions: sourcePaid,
                    ConversionRate: sourceRate);
            })
            .OrderByDescending(s => s.PaywallsShown)
            .ToList();

        return new PaywallConversionQueryResult(
            TotalPaywallsShown: totalPaywalls,
            TotalCheckoutsInitiated: totalCheckouts,
            TotalPaidConversions: totalPaid,
            OverallConversionRate: overallRate,
            CheckoutToPaidConversionRate: checkoutToPaidRate,
            AverageTimeToConversionHours: avgHours,
            ByPlan: byPlan,
            BySource: bySource);
    }

    private static string MaskGuid(Guid guid) =>
        guid.ToString("N")[..8];
}
