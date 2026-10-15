using IndiaWorks.Application.Features.E11.Implement;
using IndiaWorks.Domain.E11;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E11;

/// <summary>
/// EF Core implementation of the candidate search projection query repository.
/// </summary>
public sealed class EfCandidateSearchProjectionQueryRepository(AppDbContext dbContext) : ICandidateSearchProjectionQueryRepository
{
    public async Task<IReadOnlyList<CandidateSearchProjection>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var list = await dbContext.CandidateSearchProjections
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        return list;
    }
}