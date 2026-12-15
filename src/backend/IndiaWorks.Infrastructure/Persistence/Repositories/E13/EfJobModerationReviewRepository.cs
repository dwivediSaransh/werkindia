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
        => dbContext.JobModerationReviews.Include(r => r.JobPosting).ThenInclude(j => j!.Organisation).FirstOrDefaultAsync(r => r.JobPostingId == jobPostingId, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        => dbContext.SaveChangesAsync(cancellationToken);

    public async Task<IReadOnlyList<JobModerationReview>> GetPendingReviewsAsync(int first = 20, string? after = null, CancellationToken cancellationToken = default)
    {
        var query = dbContext.JobModerationReviews.Include(r => r.JobPosting).ThenInclude(j => j!.Organisation)
            .Where(r => r.Status == ModerationStatus.Pending);
        if (!string.IsNullOrWhiteSpace(after))
        {
            Guid jobId;
            try { jobId = Guid.Parse(System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(after))); }
            catch (Exception e) when (e is FormatException or ArgumentException) { return []; }
            var cursor = await dbContext.JobModerationReviews.AsNoTracking().Where(r => r.JobPostingId == jobId).Select(r => new { r.CreatedAt, r.Id }).FirstOrDefaultAsync(cancellationToken);
            if (cursor is null) return [];
            query = query.Where(r => r.CreatedAt > cursor.CreatedAt || (r.CreatedAt == cursor.CreatedAt && r.Id > cursor.Id));
        }
        query = query.OrderBy(r => r.CreatedAt).ThenBy(r => r.Id).Take(Math.Clamp(first, 1, 100));

        var list = await query.ToListAsync(cancellationToken);
        return (IReadOnlyList<JobModerationReview>)list;
    }
}