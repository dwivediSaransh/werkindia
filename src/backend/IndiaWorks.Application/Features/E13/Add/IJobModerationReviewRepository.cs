using IndiaWorks.Domain.E13;

namespace IndiaWorks.Application.Features.E13.Add;

public interface IJobModerationReviewRepository
{
    Task AddAsync(JobModerationReview review, CancellationToken cancellationToken = default);
    Task<JobModerationReview?> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JobModerationReview>> GetPendingReviewsAsync(int first = 20, string? after = null, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}