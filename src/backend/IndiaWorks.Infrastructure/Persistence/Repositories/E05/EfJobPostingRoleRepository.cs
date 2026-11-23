using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E05;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E05;

public sealed class EfJobPostingRoleRepository(AppDbContext dbContext) : IJobPostingRoleRepository
{
    public async Task AddAsync(JobPostingRole jobPostingRole, CancellationToken cancellationToken = default)
    {
        await dbContext.JobPostingRoles.AddAsync(jobPostingRole, cancellationToken);
    }

    public async Task<JobPostingRole?> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        return await dbContext.JobPostingRoles
            .FirstOrDefaultAsync(jpr => jpr.JobPostingId == jobPostingId, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}