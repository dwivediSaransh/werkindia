using IndiaWorks.Domain.E16;

namespace IndiaWorks.Application.Features.E16.Markets;

public sealed record MarketQuoteRequest(Guid MarketId, decimal Amount, string Currency);

public sealed record MarketQuote(
    Guid MarketId,
    string CountryCode,
    string Currency,
    decimal Amount,
    long MinorUnits,
    DateTime ExpiresAt);

public sealed class MarketQuoteException(string errorCode, string message) : Exception(message)
{
    public string ErrorCode { get; } = errorCode;
}

public interface IMarketQuoteService
{
    Task<MarketQuote> QuoteAsync(MarketQuoteRequest request, DateTime now, CancellationToken ct);
}

public sealed class MarketQuoteService(IMarketCatalog catalog) : IMarketQuoteService
{
    public async Task<MarketQuote> QuoteAsync(MarketQuoteRequest request, DateTime now, CancellationToken ct)
    {
        if (request.MarketId == Guid.Empty)
            throw new MarketQuoteException("VALIDATION_FAILED", "A market is required.");
        if (request.Amount < 0)
            throw new MarketQuoteException("VALIDATION_FAILED", "Amount must be non-negative.");
        if (string.IsNullOrWhiteSpace(request.Currency))
            throw new MarketQuoteException("VALIDATION_FAILED", "Currency is required.");

        var market = await catalog.FindByIdAsync(request.MarketId, ct);
        if (market is null)
            throw new MarketQuoteException("MARKET_NOT_FOUND", "The market was not found.");
        if (!market.Enabled)
            throw new MarketQuoteException("MARKET_NOT_ENABLED", "The market is not enabled.");
        if (!string.Equals(market.Currency, request.Currency, StringComparison.OrdinalIgnoreCase))
            throw new MarketQuoteException("CURRENCY_MISMATCH", $"The market currency is {market.Currency}, not {request.Currency}.");

        var money = Money.Create(request.Amount, market.Currency);
        return new MarketQuote(market.Id, market.CountryCode, market.Currency, money.Amount, money.ToMinorUnits(), now.AddMinutes(15));
    }
}
