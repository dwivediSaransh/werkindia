using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E05;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E05;

public sealed class EfJobPublicationEventRepository(AppDbContext dbContext) : IJobPublicationEventRepository
{
    public async Task AddAsync(JobPublicationEvent @event, CancellationToken cancellationToken = default)
    {
        await dbContext.JobPublicationEvents.AddAsync(@event, cancellationToken);
    }

    public async Task<IReadOnlyList<JobPublicationEvent>> GetByJobPostingIdAsync(
        Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        return await dbContext.JobPublicationEvents
            .Where(e => e.JobPostingId == jobPostingId)
            .OrderBy(e => e.OccurredOn)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
