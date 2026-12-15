using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E12;

namespace IndiaWorks.Application.Features.E12.Implement;

public interface IPromotionProductRepository
{
    Task<PromotionProduct?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PromotionProduct>> GetActiveProductsAsync(CancellationToken cancellationToken = default);
    Task AddAsync(PromotionProduct product, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IJobPromotionRepository
{
    Task<JobPromotion?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<JobPromotion?> GetActivePromotionByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JobPromotion>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default);
    Task AddAsync(JobPromotion promotion, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IPromotionAttributionEventRepository
{
    Task<PromotionAttributionEvent?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PromotionAttributionEvent>> GetByJobPromotionIdAsync(Guid jobPromotionId, CancellationToken cancellationToken = default);
    Task AddAsync(PromotionAttributionEvent attributionEvent, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

