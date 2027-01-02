using IndiaWorks.Application.Features.E16.Ports;
using IndiaWorks.Domain.E16;

namespace IndiaWorks.Application.Features.E16.Markets;

public sealed class MarketScopeException(
    string errorCode,
    string message,
    string? requestedCountryCode = null,
    string? canonicalCountryCode = null) : Exception(message)
{
    public string ErrorCode { get; } = errorCode;
    public string? RequestedCountryCode { get; } = requestedCountryCode;
    public string? CanonicalCountryCode { get; } = canonicalCountryCode;
}

public interface IMarketScopeResolver
{
    Task<Market> ResolveForJobAsync(Guid jobPostingId, string? requestedCountryCode, CancellationToken ct);
}

public sealed class MarketScopeResolver(IJobMarketReader jobs, IMarketCatalog catalog) : IMarketScopeResolver
{
    public async Task<Market> ResolveForJobAsync(Guid jobPostingId, string? requestedCountryCode, CancellationToken ct)
    {
        var job = await jobs.GetJobMarketAsync(jobPostingId, ct);
        if (job is null)
            throw new MarketScopeException("JOB_NOT_FOUND", "The job was not found.");

        if (!string.IsNullOrWhiteSpace(requestedCountryCode) &&
            !string.Equals(requestedCountryCode.Trim(), job.CountryCode, StringComparison.OrdinalIgnoreCase))
            throw new MarketScopeException(
                "MARKET_MISMATCH",
                $"Requested market {requestedCountryCode} does not match the job market {job.CountryCode}.",
                requestedCountryCode,
                job.CountryCode);

        var market = await catalog.FindEnabledAsync(job.CountryCode, ct);
        if (market is null)
            throw new MarketScopeException("MARKET_NOT_ENABLED", $"Market {job.CountryCode} is not enabled.", null, job.CountryCode);

        return market;
    }
}
