using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Domain.E04;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E04;

/// <summary>
/// Entity Framework implementation of ISubscriptionPlanRepository.
/// </summary>
public sealed class EfSubscriptionPlanRepository(AppDbContext dbContext) : ISubscriptionPlanRepository
{
    public async Task<SubscriptionPlan?> GetByIdAsync(Guid planId, CancellationToken cancellationToken = default)
    {
        return await dbContext.SubscriptionPlans
            .Include(p => p.Versions)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == planId, cancellationToken);
    }

    public async Task<IReadOnlyList<SubscriptionPlan>> GetActivePlansAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.SubscriptionPlans
            .Include(p => p.Versions)
            .AsNoTracking()
            .Where(p => p.IsActive)
            .ToListAsync(cancellationToken);
    }

    public async Task<SubscriptionPlan?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        return await dbContext.SubscriptionPlans
            .Include(p => p.Versions)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Code == code, cancellationToken);
    }
}