using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E14.Implement;
using IndiaWorks.Domain.E04;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E14;

public sealed class ImplementTests
{
    private readonly InMemoryPaywallConversionAnalyticsRepository _repository = new();
    private readonly PaywallConversionAnalyticsService _service;
    private readonly InMemoryEmployerFunnelAggregateRepository _funnelRepository = new();
    private readonly EmployerFunnelAggregateService _funnelService;

    public ImplementTests()
    {
        _service = new PaywallConversionAnalyticsService(
            _repository,
            NullLogger<PaywallConversionAnalyticsService>.Instance);
        _funnelService = new EmployerFunnelAggregateService(
            _funnelRepository,
            NullLogger<EmployerFunnelAggregateService>.Instance);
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

        [Fact]
        public async Task ExecuteQuery_HappyPath_ReturnsFunnelCounts()
        {
            var org = Guid.NewGuid();

            _funnelRepository.Jobs.AddRange(Enumerable.Range(1, 3));
            _funnelRepository.Applications.AddRange(Enumerable.Range(1, 7));
            _funnelRepository.Unlocks.AddRange(Enumerable.Range(1, 2));
            _funnelRepository.Contacts.AddRange(Enumerable.Range(1, 1));
            _funnelRepository.Interviews.AddRange(Enumerable.Range(1, 1));
            _funnelRepository.Offers.AddRange(Enumerable.Range(1, 0));
            _funnelRepository.Hires.AddRange(Enumerable.Range(1, 1));

            var request = new EmployerFunnelAggregateQueryRequest(org, SinceUtc: null);
            var result = await _funnelService.ExecuteQueryAsync(request, CancellationToken.None);

            Assert.Equal(org, result.OrganisationId);
            Assert.Equal(3, result.Jobs);
            Assert.Equal(7, result.Applications);
            Assert.Equal(2, result.Unlocks);
            Assert.Equal(1, result.Contacts);
            Assert.Equal(1, result.Interviews);
            Assert.Equal(0, result.Offers);
            Assert.Equal(1, result.Hires);
        }

        [Fact]
        public async Task ExecuteQuery_ZeroData_ReturnsAllZeroCounts()
        {
            var org = Guid.NewGuid();
            var request = new EmployerFunnelAggregateQueryRequest(org, SinceUtc: null);
            var result = await _funnelService.ExecuteQueryAsync(request, CancellationToken.None);

            Assert.Equal(org, result.OrganisationId);
            Assert.Equal(0, result.Jobs);
            Assert.Equal(0, result.Applications);
            Assert.Equal(0, result.Unlocks);
            Assert.Equal(0, result.Contacts);
            Assert.Equal(0, result.Interviews);
            Assert.Equal(0, result.Offers);
            Assert.Equal(0, result.Hires);
        }

        [Fact]
        public async Task ExecuteQuery_EmptyOrganisationId_ThrowsArgumentException()
        {
            var request = new EmployerFunnelAggregateQueryRequest(Guid.Empty, SinceUtc: null);
            var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
                _funnelService.ExecuteQueryAsync(request, CancellationToken.None));
            Assert.Equal("request", exception.ParamName);
        }

        [Fact]
        public async Task ExecuteQuery_DoesNotLogContactOrIdentityData()
        {
            var messages = new List<string>();
            var logger = new SpyLogger<EmployerFunnelAggregateService>(messages);
            var service = new EmployerFunnelAggregateService(_funnelRepository, logger);

            var org = Guid.NewGuid();
            _funnelRepository.Jobs.AddRange(Enumerable.Range(1, 1));

            var request = new EmployerFunnelAggregateQueryRequest(org, SinceUtc: null);
            await service.ExecuteQueryAsync(request, CancellationToken.None);

            var log = string.Join(Environment.NewLine, messages);
            Assert.DoesNotContain(org.ToString(), log);
            Assert.DoesNotContain("9876543210", log);
            Assert.DoesNotContain("@", log);
            Assert.Contains("funnel aggregate", log, StringComparison.OrdinalIgnoreCase);
        }

        private sealed class SpyLogger<T> : ILogger<T>
        {
            private readonly List<string> _messages;
            public SpyLogger(List<string> messages)
            {
                _messages = messages;
            }

            public List<string> Messages => _messages;
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => _messages.Add(formatter(state, exception));
        }

        private sealed class InMemoryEmployerFunnelAggregateRepository : IEmployerFunnelAggregateRepository
        {
            public List<int> Jobs { get; } = new();
            public List<int> Applications { get; } = new();
            public List<int> Unlocks { get; } = new();
            public List<int> Contacts { get; } = new();
            public List<int> Interviews { get; } = new();
            public List<int> Offers { get; } = new();
            public List<int> Hires { get; } = new();

            public Task<EmployerFunnelAggregateQueryResult> GetFunnelAggregatesAsync(
                Guid organisationId, DateTime? sinceUtc, CancellationToken ct = default)
            {
                return Task.FromResult(new EmployerFunnelAggregateQueryResult(
                    organisationId,
                    Jobs.Count,
                    Applications.Count,
                    Unlocks.Count,
                    Contacts.Count,
                    Interviews.Count,
                    Offers.Count,
                    Hires.Count));
            }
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
