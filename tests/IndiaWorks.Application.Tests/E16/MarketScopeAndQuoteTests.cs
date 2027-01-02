using IndiaWorks.Application.Features.E16;
using IndiaWorks.Application.Features.E16.Markets;
using IndiaWorks.Application.Features.E16.Ports;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E16;
using Xunit;

namespace IndiaWorks.Application.Tests.Features.E16.Markets;

public sealed class MarketScopeAndQuoteTests
{
    private static readonly DateTime Now = new(2027, 1, 2, 9, 30, 0, DateTimeKind.Utc);

    private sealed class FakeJobMarketReader(Dictionary<Guid, JobMarketInfo> jobs) : IJobMarketReader
    {
        public Task<JobMarketInfo?> GetJobMarketAsync(Guid jobPostingId, CancellationToken ct) =>
            Task.FromResult(jobs.GetValueOrDefault(jobPostingId));
    }

    private sealed class FakeMarketCatalog(params Market[] markets) : IMarketCatalog
    {
        public Task<Market?> FindEnabledAsync(string countryCode, CancellationToken ct) =>
            Task.FromResult(markets.FirstOrDefault(m =>
                string.Equals(m.CountryCode, countryCode.Trim(), StringComparison.OrdinalIgnoreCase) && m.Enabled));

        public Task<Market?> FindByIdAsync(Guid marketId, CancellationToken ct) =>
            Task.FromResult(markets.FirstOrDefault(m => m.Id == marketId));
    }

    private static Market CreateMarket(string country, string currency, bool enabled) =>
        Market.Create(
            Guid.NewGuid(),
            country,
            currency,
            country == "JP" ? "ja-JP" : "en-IN",
            country == "JP" ? "Asia/Tokyo" : "Asia/Kolkata",
            "Test",
            enabled,
            Now);

    [Fact]
    public async Task Scope_Uses_Server_Job_Market_And_Rejects_Caller_Supplied_Mismatch()
    {
        var india = CreateMarket("IN", "INR", true);
        var japan = CreateMarket("JP", "JPY", true);
        var jobId = Guid.NewGuid();
        var jobs = new Dictionary<Guid, JobMarketInfo>
        {
            [jobId] = new(Guid.NewGuid(), DraftStatus.Published, "IN", null, Now)
        };
        var resolver = new MarketScopeResolver(new FakeJobMarketReader(jobs), new FakeMarketCatalog(india, japan));

        var resolved = await resolver.ResolveForJobAsync(jobId, "in", CancellationToken.None);
        Assert.Equal(india.Id, resolved.Id);

        var ex = await Assert.ThrowsAsync<MarketScopeException>(
            () => resolver.ResolveForJobAsync(jobId, "JP", CancellationToken.None));
        Assert.Equal("MARKET_MISMATCH", ex.ErrorCode);
        Assert.Equal("JP", ex.RequestedCountryCode);
        Assert.Equal("IN", ex.CanonicalCountryCode);
    }

    [Fact]
    public async Task Scope_Fails_Closed_When_Job_Market_Is_Disabled()
    {
        var india = CreateMarket("IN", "INR", false);
        var jobId = Guid.NewGuid();
        var jobs = new Dictionary<Guid, JobMarketInfo>
        {
            [jobId] = new(Guid.NewGuid(), DraftStatus.Published, "IN", null, Now)
        };
        var resolver = new MarketScopeResolver(new FakeJobMarketReader(jobs), new FakeMarketCatalog(india));

        var ex = await Assert.ThrowsAsync<MarketScopeException>(
            () => resolver.ResolveForJobAsync(jobId, null, CancellationToken.None));
        Assert.Equal("MARKET_NOT_ENABLED", ex.ErrorCode);
    }

    [Fact]
    public async Task Quote_Uses_Market_Currency_And_Zero_Minor_Units_For_Jpy()
    {
        var japan = CreateMarket("JP", "JPY", true);
        var quote = await new MarketQuoteService(new FakeMarketCatalog(japan))
            .QuoteAsync(new MarketQuoteRequest(japan.Id, 1000m, "JPY"), Now, CancellationToken.None);

        Assert.Equal("JPY", quote.Currency);
        Assert.Equal(1000, quote.MinorUnits);
        Assert.Equal(Now.AddMinutes(15), quote.ExpiresAt);
    }

    [Fact]
    public async Task Quote_Rejects_Currency_Mismatch_And_Disabled_Market()
    {
        var japan = CreateMarket("JP", "JPY", true);
        var service = new MarketQuoteService(new FakeMarketCatalog(japan));
        await Assert.ThrowsAsync<MarketQuoteException>(() =>
            service.QuoteAsync(new MarketQuoteRequest(japan.Id, 1000m, "INR"), Now, CancellationToken.None));

        var disabled = CreateMarket("IN", "INR", false);
        var disabledService = new MarketQuoteService(new FakeMarketCatalog(disabled));
        var ex = await Assert.ThrowsAsync<MarketQuoteException>(() =>
            disabledService.QuoteAsync(new MarketQuoteRequest(disabled.Id, 100m, "INR"), Now, CancellationToken.None));
        Assert.Equal("MARKET_NOT_ENABLED", ex.ErrorCode);
    }
}
