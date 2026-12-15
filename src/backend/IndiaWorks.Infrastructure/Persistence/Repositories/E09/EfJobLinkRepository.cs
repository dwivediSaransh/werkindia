using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Domain.E09;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E09;

public sealed class EfJobLinkRepository(AppDbContext dbContext) : IJobLinkRepository
{
    public async Task<JobPublicLink?> GetPublicLinkByJobIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Set<JobPublicLink>()
            .Include(x => x.JobPosting)
            .FirstOrDefaultAsync(x => x.JobPostingId == jobPostingId, cancellationToken);
    }

    public async Task<JobPublicLink?> GetPublicLinkByCodeAsync(string publicCode, CancellationToken cancellationToken = default)
    {
        return await dbContext.Set<JobPublicLink>()
            .Include(x => x.JobPosting)
            .FirstOrDefaultAsync(x => x.PublicCode == publicCode, cancellationToken);
    }

    public async Task AddPublicLinkAsync(JobPublicLink link, CancellationToken cancellationToken = default)
    {
        await dbContext.Set<JobPublicLink>().AddAsync(link, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AddShareLinkAsync(JobShareLink link, CancellationToken cancellationToken = default)
    {
        await dbContext.Set<JobShareLink>().AddAsync(link, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<JobShareLink?> GetShareLinkAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Set<JobShareLink>()
            .Include(x => x.JobPosting)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }
}
