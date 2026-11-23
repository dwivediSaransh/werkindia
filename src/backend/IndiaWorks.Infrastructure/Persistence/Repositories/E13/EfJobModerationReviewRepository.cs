using IndiaWorks.Application.Features.E13.Add;
using IndiaWorks.Domain.E13;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E13;

public sealed class EfJobModerationReviewRepository(AppDbContext dbContext) : IJobModerationReviewRepository
{
    public Task AddAsync(JobModerationReview review, CancellationToken cancellationToken = default)
    {
        dbContext.JobModerationReviews.Add(review);
        return Task.CompletedTask;
    }

    public Task<JobModerationReview?> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
        => Task.FromResult(dbContext.JobModerationReviews.FirstOrDefault(r => r.JobPostingId == jobPostingId));

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        => dbContext.SaveChangesAsync(cancellationToken);

    public async Task<IReadOnlyList<JobModerationReview>> GetPendingReviewsAsync(int first = 20, string? after = null, CancellationToken cancellationToken = default)
    {
        var query = dbContext.JobModerationReviews
            .Where(r => r.Status == ModerationStatus.Pending)
            .OrderBy(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .Take(first);

        if (!string.IsNullOrEmpty(after))
        {
            if (Guid.TryParse(after, out var cursorId))
            {
                query = query.Where(r => r.Id > cursorId);
            }
        }

        var list = await query.ToListAsync(cancellationToken);
        return (IReadOnlyList<JobModerationReview>)list;
    }
}