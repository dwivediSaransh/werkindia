using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E09;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E09;

public sealed class EfSavedJobRepository(AppDbContext dbContext) : ISavedJobRepository
{
    public Task<Guid?> FindProfileIdAsync(Guid userAccountId, CancellationToken cancellationToken) =>
        dbContext.CandidateProfiles.Where(x => x.UserAccountId == userAccountId)
            .Select(x => (Guid?)x.Id).SingleOrDefaultAsync(cancellationToken);

    public Task<bool> IsOpenPostingAsync(Guid jobPostingId, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        return dbContext.JobPostings.AnyAsync(x => x.Id == jobPostingId && x.Status == DraftStatus.Published &&
            (x.ExpiresAt == null || x.ExpiresAt > now), cancellationToken);
    }

    public async Task<bool> TryAddAsync(SavedJob savedJob, CancellationToken cancellationToken)
    {
        dbContext.Set<SavedJob>().Add(savedJob);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            dbContext.Entry(savedJob).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<bool> RemoveAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken cancellationToken)
    {
        var removed = await dbContext.Set<SavedJob>()
            .Where(x => x.CandidateProfileId == candidateProfileId && x.JobPostingId == jobPostingId)
            .ExecuteDeleteAsync(cancellationToken);
        return removed > 0;
    }

    public async Task<IReadOnlyList<SavedJob>> GetByCandidateAsync(
        Guid candidateProfileId, int skip, int take, CancellationToken cancellationToken = default)
    {
        return await dbContext.Set<SavedJob>()
            .Where(x => x.CandidateProfileId == candidateProfileId)
            .OrderByDescending(x => x.SavedAt)
            .ThenBy(x => x.JobPostingId)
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
