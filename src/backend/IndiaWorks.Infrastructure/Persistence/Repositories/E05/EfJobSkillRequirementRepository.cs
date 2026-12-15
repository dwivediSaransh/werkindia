using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E05;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E05;

public sealed class EfJobSkillRequirementRepository(AppDbContext dbContext) : IJobSkillRequirementRepository
{
    public async Task AddAsync(JobSkillRequirement requirement, CancellationToken cancellationToken = default)
    {
        await dbContext.JobSkillRequirements.AddAsync(requirement, cancellationToken);
    }

    public async Task<IReadOnlyList<JobSkillRequirement>> GetByJobPostingIdAsync(
        Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        return await dbContext.JobSkillRequirements
            .Where(r => r.JobPostingId == jobPostingId)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
