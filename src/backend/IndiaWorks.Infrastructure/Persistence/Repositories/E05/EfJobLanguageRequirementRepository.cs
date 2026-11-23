using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E05;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E05;

public sealed class EfJobLanguageRequirementRepository(AppDbContext dbContext) : IJobLanguageRequirementRepository
{
    public async Task AddAsync(JobLanguageRequirement requirement, CancellationToken cancellationToken = default)
    {
        await dbContext.JobLanguageRequirements.AddAsync(requirement, cancellationToken);
    }

    public async Task<IReadOnlyList<JobLanguageRequirement>> GetByJobPostingIdAsync(
        Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        return await dbContext.JobLanguageRequirements
            .Where(r => r.JobPostingId == jobPostingId)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
