using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E12.Implement;
using IndiaWorks.Domain.E12;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E12;

public sealed class EfPromotionProductRepository(AppDbContext context) : IPromotionProductRepository
{
    public async Task<PromotionProduct?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.PromotionProducts
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<PromotionProduct>> GetActiveProductsAsync(CancellationToken cancellationToken = default)
    {
        return await context.PromotionProducts
            .Where(p => p.Status == PromotionStatus.Active)
            .OrderBy(p => p.CreditCost)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(PromotionProduct product, CancellationToken cancellationToken = default)
    {
        await context.PromotionProducts.AddAsync(product, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await context.SaveChangesAsync(cancellationToken);
    }
}
