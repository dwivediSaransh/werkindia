using IndiaWorks.Application.Features.E16.Markets;
using IndiaWorks.Domain.E16;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E16;

public sealed class EfMarketCatalog(AppDbContext db) : IMarketCatalog
{
    public Task<Market?> FindEnabledAsync(string countryCode, CancellationToken ct)
    {
        var code = countryCode.Trim().ToUpperInvariant();
        return db.Markets
            .AsNoTracking()
            .SingleOrDefaultAsync(m => m.CountryCode == code && m.Enabled, ct);
    }

    public Task<Market?> FindByIdAsync(Guid marketId, CancellationToken ct) =>
        db.Markets.AsNoTracking().FirstOrDefaultAsync(m => m.Id == marketId, ct);
}
