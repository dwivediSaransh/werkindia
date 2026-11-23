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

public sealed class EfJobPromotionRepository(AppDbContext context) : IJobPromotionRepository
{
    public async Task<JobPromotion?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.JobPromotions
            .Include(p => p.PromotionProduct)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task<JobPromotion?> GetActivePromotionByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        return await context.JobPromotions
            .Include(p => p.PromotionProduct)
            .Where(p => p.JobPostingId == jobPostingId && p.Status == PromotionStatus.Active)
            .OrderByDescending(p => p.EndDate)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<JobPromotion>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        return await context.JobPromotions
            .Include(p => p.PromotionProduct)
            .Where(p => p.JobPostingId == jobPostingId)
            .OrderByDescending(p => p.StartDate)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(JobPromotion promotion, CancellationToken cancellationToken = default)
    {
        await context.JobPromotions.AddAsync(promotion, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await context.SaveChangesAsync(cancellationToken);
    }
}
