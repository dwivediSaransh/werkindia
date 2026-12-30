using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E09;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E09;

public sealed class EfJobLinkRepository(AppDbContext dbContext) : IJobLinkRepository
{
    public async Task<JobPublicLink?> GetPublicLinkByJobIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Set<JobPublicLink>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.JobPostingId == jobPostingId, cancellationToken);
    }

    public async Task<JobPublicLink?> GetPublicLinkByCodeAsync(string publicCode, CancellationToken cancellationToken = default)
    {
        return await dbContext.Set<JobPublicLink>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.PublicCode == publicCode, cancellationToken);
    }

    public Task<JobPosting?> GetPostingAsync(Guid jobPostingId, CancellationToken cancellationToken = default) =>
        dbContext.JobPostings.AsNoTracking().SingleOrDefaultAsync(job => job.Id == jobPostingId, cancellationToken);

    public async Task<bool> TrySaveShareAsync(JobShareLink share, JobPublicLink? newPublicLink,
        CancellationToken cancellationToken = default)
    {
        if (newPublicLink is not null) dbContext.Add(newPublicLink);
        dbContext.Add(share);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (newPublicLink is not null &&
            ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            dbContext.Entry(share).State = EntityState.Detached;
            dbContext.Entry(newPublicLink).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<JobShareLink?> GetShareLinkAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Set<JobShareLink>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }
}
