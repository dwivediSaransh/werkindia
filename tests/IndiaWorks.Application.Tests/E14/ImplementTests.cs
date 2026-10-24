using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E14.Implement;
using IndiaWorks.Domain.E04;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E14;

public sealed class ImplementTests
{
    private readonly InMemoryPaywallConversionAnalyticsRepository _repository = new();
    private readonly PaywallConversionAnalyticsService _service;

    public ImplementTests()
    {
        _service = new PaywallConversionAnalyticsService(
            _repository,
            NullLogger<PaywallConversionAnalyticsService>.Instance);
    }

    [Fact]
    public async Task ExecuteQuery_HappyPath_ReturnsExpectedCountsRatesAndGroupings()
    {
        // Arrange: 2 orgs with paywalls
        var org1 = Guid.NewGuid();
        var org2 = Guid.NewGuid();
        var candidate1 = Guid.NewGuid();
        var candidate2 = Guid.NewGuid();
        var plan1 = Guid.NewGuid();

        var pw1 = CandidatePaywallEvent.Create(
            org1, candidate1, "Limit reached", "CandidateSearch",
            freeLimit: 5, freeUsed: 5, freeRemaining: 0,
            accessSource: AccessSource.FreeAllowance, correlationId: Guid.NewGuid());
        var pw2 = CandidatePaywallEvent.Create(
            org2, candidate2, "Limit reached", "ApplicantView",
            freeLimit: 5, freeUsed: 5, freeRemaining: 0,
            accessSource: AccessSource.FreeAllowance, correlationId: Guid.NewGuid());

        _repository.PaywallEvents.AddRange([pw1, pw2]);

        // Checkout event
        _repository.CheckoutEvents.Add(
            BillingWebhookInbox.Create(
                "Stripe", "evt_123", "checkout.session.completed",
                signatureVerified: true, payloadHash: "hash123", metadata: "checkout"));

        // Subscription conversion for org1
        var sub1 = OrganisationSubscription.Create(
            org1, plan1, DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(29));
        sub1.UpdateStatus(SubscriptionStatus.Active);
        _repository.Subscriptions.Add(sub1);

        // Act
        var result = await _service.ExecuteQueryAsync(new PaywallConversionQueryRequest());

        // Assert
        Assert.Equal(2, result.TotalPaywallsShown);
        Assert.Equal(1, result.TotalCheckoutsInitiated);
        Assert.Equal(1, result.TotalPaidConversions);
        Assert.Equal(0.5, result.OverallConversionRate);
        Assert.Equal(1.0, result.CheckoutToPaidConversionRate);
        Assert.Single(result.ByPlan);
        Assert.Equal(plan1.ToString(), result.ByPlan[0].PlanId);
        Assert.Equal(2, result.BySource.Count);
    }

    [Fact]
    public async Task ExecuteQuery_FilterByDateRange_FiltersCorrectly()
    {
        var org = Guid.NewGuid();
        var oldDate = DateTime.UtcNow.AddDays(-10);
        var recentDate = DateTime.UtcNow.AddDays(-1);

        var oldEvent = CandidatePaywallEvent.Create(
            org, Guid.NewGuid(), "Limit reached", "Search",
            freeLimit: 5, freeUsed: 5, freeRemaining: 0,
            accessSource: AccessSource.FreeAllowance, correlationId: Guid.NewGuid());
        typeof(CandidatePaywallEvent).GetProperty("CreatedAt")!.SetValue(oldEvent, oldDate);

        var recentEvent = CandidatePaywallEvent.Create(
            org, Guid.NewGuid(), "Limit reached", "Search",
            freeLimit: 5, freeUsed: 5, freeRemaining: 0,
            accessSource: AccessSource.FreeAllowance, correlationId: Guid.NewGuid());
        typeof(CandidatePaywallEvent).GetProperty("CreatedAt")!.SetValue(recentEvent, recentDate);

        _repository.PaywallEvents.AddRange([oldEvent, recentEvent]);

        // Query only last 3 days
        var request = new PaywallConversionQueryRequest(FromUtc: DateTime.UtcNow.AddDays(-3));
        var result = await _service.ExecuteQueryAsync(request);

        Assert.Equal(1, result.TotalPaywallsShown);
    }

    [Fact]
    public async Task ExecuteQuery_FilterByOrganisationId_FiltersCorrectly()
    {
        var targetOrg = Guid.NewGuid();
        var otherOrg = Guid.NewGuid();

        _repository.PaywallEvents.Add(CandidatePaywallEvent.Create(
            targetOrg, Guid.NewGuid(), "Limit reached", "Search",
            freeLimit: 5, freeUsed: 5, freeRemaining: 0,
            accessSource: AccessSource.FreeAllowance, correlationId: Guid.NewGuid()));
        _repository.PaywallEvents.Add(CandidatePaywallEvent.Create(
            otherOrg, Guid.NewGuid(), "Limit reached", "Search",
            freeLimit: 5, freeUsed: 5, freeRemaining: 0,
            accessSource: AccessSource.FreeAllowance, correlationId: Guid.NewGuid()));

        var request = new PaywallConversionQueryRequest(OrganisationId: targetOrg);
        var result = await _service.ExecuteQueryAsync(request);

        Assert.Equal(1, result.TotalPaywallsShown);
    }

    [Fact]
    public async Task ExecuteQuery_ZeroPaywalls_ReturnsZeroWithoutDivisionByZero()
    {
        var result = await _service.ExecuteQueryAsync(new PaywallConversionQueryRequest());

        Assert.Equal(0, result.TotalPaywallsShown);
        Assert.Equal(0, result.TotalCheckoutsInitiated);
        Assert.Equal(0, result.TotalPaidConversions);
        Assert.Equal(0.0, result.OverallConversionRate);
        Assert.Equal(0.0, result.CheckoutToPaidConversionRate);
        Assert.Equal(0.0, result.AverageTimeToConversionHours);
        Assert.Empty(result.ByPlan);
        Assert.Empty(result.BySource);
    }

    [Fact]
    public async Task ExecuteQuery_PrivacyInvariant_NoCandidatePiiOrSecretsLeaked()
    {
        var org = Guid.NewGuid();
        var candidate = Guid.NewGuid();

        _repository.PaywallEvents.Add(CandidatePaywallEvent.Create(
            org, candidate, "Free unlock limit of 5 exceeded", "CandidateProfileView",
            freeLimit: 5, freeUsed: 5, freeRemaining: 0,
            accessSource: AccessSource.FreeAllowance, correlationId: Guid.NewGuid()));

        var result = await _service.ExecuteQueryAsync(new PaywallConversionQueryRequest());

        // Result DTO contains only metrics, plans, and sources; no candidate fields exist
        Assert.NotNull(result);
        var json = System.Text.Json.JsonSerializer.Serialize(result);
        Assert.DoesNotContain(candidate.ToString(), json);
        Assert.DoesNotContain("phone", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("email", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("aadhaar", json, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class InMemoryPaywallConversionAnalyticsRepository : IPaywallConversionAnalyticsRepository
    {
        public List<CandidatePaywallEvent> PaywallEvents { get; } = new();
        public List<OrganisationSubscription> Subscriptions { get; } = new();
        public List<BillingWebhookInbox> CheckoutEvents { get; } = new();

        public Task<IReadOnlyList<CandidatePaywallEvent>> GetPaywallEventsAsync(
            DateTime? fromUtc, DateTime? toUtc, Guid? organisationId, CancellationToken ct = default)
        {
            var query = PaywallEvents.AsEnumerable();
            if (fromUtc.HasValue) query = query.Where(e => e.CreatedAt >= fromUtc.Value);
            if (toUtc.HasValue) query = query.Where(e => e.CreatedAt <= toUtc.Value);
            if (organisationId.HasValue && organisationId.Value != Guid.Empty) query = query.Where(e => e.OrganisationId == organisationId.Value);
            return Task.FromResult<IReadOnlyList<CandidatePaywallEvent>>(query.ToList());
        }

        public Task<IReadOnlyList<OrganisationSubscription>> GetSubscriptionsAsync(
            DateTime? fromUtc, DateTime? toUtc, Guid? organisationId, CancellationToken ct = default)
        {
            var query = Subscriptions.AsEnumerable();
            if (fromUtc.HasValue) query = query.Where(s => s.CreatedAt >= fromUtc.Value);
            if (toUtc.HasValue) query = query.Where(s => s.CreatedAt <= toUtc.Value);
            if (organisationId.HasValue && organisationId.Value != Guid.Empty) query = query.Where(s => s.OrganisationId == organisationId.Value);
            return Task.FromResult<IReadOnlyList<OrganisationSubscription>>(query.ToList());
        }

        public Task<IReadOnlyList<BillingWebhookInbox>> GetCheckoutEventsAsync(
            DateTime? fromUtc, DateTime? toUtc, CancellationToken ct = default)
        {
            var query = CheckoutEvents.AsEnumerable();
            if (fromUtc.HasValue) query = query.Where(b => b.ReceivedAt >= fromUtc.Value);
            if (toUtc.HasValue) query = query.Where(b => b.ReceivedAt <= toUtc.Value);
            return Task.FromResult<IReadOnlyList<BillingWebhookInbox>>(query.ToList());
        }
    }
}
