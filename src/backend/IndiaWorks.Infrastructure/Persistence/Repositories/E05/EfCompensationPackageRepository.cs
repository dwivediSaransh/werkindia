using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E05;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E05;

public sealed class EfCompensationPackageRepository(AppDbContext dbContext) : ICompensationPackageRepository
{
    public async Task AddAsync(CompensationPackage compensation, CancellationToken cancellationToken = default)
    {
        await dbContext.CompensationPackages.AddAsync(compensation, cancellationToken);
    }

    public async Task<CompensationPackage?> GetByJobPostingIdAsync(
        Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        return await dbContext.CompensationPackages
            .FirstOrDefaultAsync(c => c.JobPostingId == jobPostingId, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
