using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Domain.E07;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E07;

public sealed class EfJobSearchProjectionRepository(AppDbContext dbContext) : IJobSearchProjectionRepository
{
    public async Task<JobSearchProjection?> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        return await dbContext.JobSearchProjections
            .Include(x => x.Skills)
            .Include(x => x.Languages)
            .Include(x => x.Credentials)
            .Include(x => x.Assets)
            .Include(x => x.Benefits)
            .Include(x => x.Geographies)
            .FirstOrDefaultAsync(x => x.JobPostingId == jobPostingId, cancellationToken);
    }

    public async Task<JobSearchProjection?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.JobSearchProjections
            .Include(x => x.Skills)
            .Include(x => x.Languages)
            .Include(x => x.Credentials)
            .Include(x => x.Assets)
            .Include(x => x.Benefits)
            .Include(x => x.Geographies)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task UpsertAsync(JobSearchProjection projection, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.JobSearchProjections
            .Include(x => x.Skills)
            .Include(x => x.Languages)
            .Include(x => x.Credentials)
            .Include(x => x.Assets)
            .Include(x => x.Benefits)
            .Include(x => x.Geographies)
            .FirstOrDefaultAsync(x => x.JobPostingId == projection.JobPostingId, cancellationToken);

        if (existing != null)
        {
            dbContext.JobSearchProjections.Remove(existing);
        }

        await dbContext.JobSearchProjections.AddAsync(projection, cancellationToken);
    }

    public async Task DeleteByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.JobSearchProjections
            .FirstOrDefaultAsync(x => x.JobPostingId == jobPostingId, cancellationToken);

        if (existing != null)
        {
            dbContext.JobSearchProjections.Remove(existing);
        }
    }

    public async Task<IReadOnlyList<JobSearchProjection>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.JobSearchProjections
            .Where(projection => dbContext.JobPostings.Any(job => job.Id == projection.JobPostingId && job.Status == IndiaWorks.Domain.E05.DraftStatus.Published && (job.ExpiresAt == null || job.ExpiresAt > DateTime.UtcNow)))
            .Include(x => x.Skills)
            .Include(x => x.Languages)
            .Include(x => x.Credentials)
            .Include(x => x.Assets)
            .Include(x => x.Benefits)
            .Include(x => x.Geographies)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task TruncateAllAsync(CancellationToken cancellationToken = default)
    {
        dbContext.JobSearchProjections.RemoveRange(dbContext.JobSearchProjections);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
