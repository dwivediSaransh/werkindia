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

public sealed class EfPromotionAttributionEventRepository(AppDbContext context) : IPromotionAttributionEventRepository
{
    public async Task<PromotionAttributionEvent?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.PromotionAttributionEvents
            .Include(e => e.JobPromotion)
            .Include(e => e.CandidateProfile)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<PromotionAttributionEvent>> GetByJobPromotionIdAsync(Guid jobPromotionId, CancellationToken cancellationToken = default)
    {
        return await context.PromotionAttributionEvents
            .Where(e => e.JobPromotionId == jobPromotionId)
            .OrderByDescending(e => e.OccurredAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(PromotionAttributionEvent attributionEvent, CancellationToken cancellationToken = default)
    {
        await context.PromotionAttributionEvents.AddAsync(attributionEvent, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await context.SaveChangesAsync(cancellationToken);
    }
}
