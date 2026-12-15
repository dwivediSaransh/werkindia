using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E07;

public sealed class EfCandidateProfileRepository(AppDbContext dbContext) : ICandidateProfileRepository
{
    public async Task<CandidateProfile?> GetByIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
    {
        return await dbContext.CandidateProfiles
            .FirstOrDefaultAsync(c => c.Id == candidateProfileId, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
