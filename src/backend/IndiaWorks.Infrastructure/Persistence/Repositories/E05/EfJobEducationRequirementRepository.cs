using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E05;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E05;

public sealed class EfJobEducationRequirementRepository(AppDbContext dbContext) : IJobEducationRequirementRepository
{
    public async Task AddAsync(JobEducationRequirement requirement, CancellationToken cancellationToken = default)
    {
        await dbContext.JobEducationRequirements.AddAsync(requirement, cancellationToken);
    }

    public async Task<IReadOnlyList<JobEducationRequirement>> GetByJobPostingIdAsync(
        Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        return await dbContext.JobEducationRequirements
            .Where(r => r.JobPostingId == jobPostingId)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
