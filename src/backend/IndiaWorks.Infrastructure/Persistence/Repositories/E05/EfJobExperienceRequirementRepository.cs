using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E05;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E05;

public sealed class EfJobExperienceRequirementRepository(AppDbContext dbContext) : IJobExperienceRequirementRepository
{
    public async Task AddAsync(JobExperienceRequirement requirement, CancellationToken cancellationToken = default)
    {
        await dbContext.JobExperienceRequirements.AddAsync(requirement, cancellationToken);
    }

    public async Task<IReadOnlyList<JobExperienceRequirement>> GetByJobPostingIdAsync(
        Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        return await dbContext.JobExperienceRequirements
            .Where(r => r.JobPostingId == jobPostingId)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
