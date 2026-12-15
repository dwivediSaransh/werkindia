using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E05;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E05;

public sealed class EfJobLocationRepository(AppDbContext dbContext) : IJobLocationRepository
{
    public async Task AddAsync(JobLocation jobLocation, CancellationToken cancellationToken = default)
    {
        await dbContext.JobLocations.AddAsync(jobLocation, cancellationToken);
    }

    public async Task<JobLocation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.JobLocations.FindAsync(new object[] { id }, cancellationToken);
    }

    public async Task<IReadOnlyList<JobLocation>> GetByJobPostingIdAsync(
        Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        return await dbContext.JobLocations
            .Where(l => l.JobPostingId == jobPostingId)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
