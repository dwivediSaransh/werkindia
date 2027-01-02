using IndiaWorks.Domain.E16;

namespace IndiaWorks.Application.Features.E16.Markets;

public interface IMarketCatalog
{
    Task<Market?> FindEnabledAsync(string countryCode, CancellationToken ct);
    Task<Market?> FindByIdAsync(Guid marketId, CancellationToken ct);
}
