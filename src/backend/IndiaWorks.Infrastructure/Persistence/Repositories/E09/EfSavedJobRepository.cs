using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Domain.E09;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E09;

public sealed class EfSavedJobRepository(AppDbContext dbContext) : ISavedJobRepository
{
    public async Task<bool> ExistsAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Set<SavedJob>()
            .AnyAsync(x => x.CandidateProfileId == candidateProfileId && x.JobPostingId == jobPostingId, cancellationToken);
    }

    public async Task<SavedJob?> GetAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Set<SavedJob>()
            .FirstOrDefaultAsync(x => x.CandidateProfileId == candidateProfileId && x.JobPostingId == jobPostingId, cancellationToken);
    }

    public async Task AddAsync(SavedJob savedJob, CancellationToken cancellationToken = default)
    {
        await dbContext.Set<SavedJob>().AddAsync(savedJob, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(SavedJob savedJob, CancellationToken cancellationToken = default)
    {
        dbContext.Set<SavedJob>().Remove(savedJob);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SavedJob>> GetByCandidateAsync(
        Guid candidateProfileId, int skip, int take, CancellationToken cancellationToken = default)
    {
        return await dbContext.Set<SavedJob>()
            .Where(x => x.CandidateProfileId == candidateProfileId)
            .OrderByDescending(x => x.SavedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountByCandidateAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Set<SavedJob>()
            .CountAsync(x => x.CandidateProfileId == candidateProfileId, cancellationToken);
    }
}
