using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E04;

namespace IndiaWorks.Application.Features.E14.Implement;

/// <summary>
/// Data port for querying paywall events, checkout signals, and subscription conversions (IW8-257).
/// </summary>
public interface IPaywallConversionAnalyticsRepository
{
    Task<IReadOnlyList<CandidatePaywallEvent>> GetPaywallEventsAsync(
        DateTime? fromUtc,
        DateTime? toUtc,
        Guid? organisationId,
        CancellationToken ct = default);

    Task<IReadOnlyList<OrganisationSubscription>> GetSubscriptionsAsync(
        DateTime? fromUtc,
        DateTime? toUtc,
        Guid? organisationId,
        CancellationToken ct = default);

    Task<IReadOnlyList<BillingWebhookInbox>> GetCheckoutEventsAsync(
        DateTime? fromUtc,
        DateTime? toUtc,
        CancellationToken ct = default);
}
