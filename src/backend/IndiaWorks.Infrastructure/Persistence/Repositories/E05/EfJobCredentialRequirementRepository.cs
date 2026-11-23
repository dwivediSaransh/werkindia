using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E05;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E05;

public sealed class EfJobCredentialRequirementRepository(AppDbContext dbContext) : IJobCredentialRequirementRepository
{
    public async Task AddAsync(JobCredentialRequirement requirement, CancellationToken cancellationToken = default)
    {
        await dbContext.JobCredentialRequirements.AddAsync(requirement, cancellationToken);
    }

    public async Task<IReadOnlyList<JobCredentialRequirement>> GetByJobPostingIdAsync(
        Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        return await dbContext.JobCredentialRequirements
            .Where(r => r.JobPostingId == jobPostingId)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
