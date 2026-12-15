using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E11.Implement;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E11;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E11;

/// <summary>
/// EF Core implementation of candidate search projection write and rebuild query repository.
/// </summary>
public sealed class EfCandidateSearchProjectionWriteRepository(AppDbContext dbContext) : ICandidateSearchProjectionWriteRepository
{
    public async Task<IReadOnlyList<CandidateProfile>> GetCandidateProfilesAsync(
        DateTime? sinceUtc = null,
        int limit = 1000,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.CandidateProfiles.AsNoTracking();
        if (sinceUtc.HasValue)
        {
            query = query.Where(c => c.CreatedAt >= sinceUtc.Value);
        }
        return await query
            .OrderBy(c => c.CreatedAt)
            .ThenBy(c => c.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task TruncateAsync(CancellationToken cancellationToken = default)
    {
        dbContext.CandidateSearchSkillBridges.RemoveRange(dbContext.CandidateSearchSkillBridges);
        dbContext.CandidateSearchLanguageBridges.RemoveRange(dbContext.CandidateSearchLanguageBridges);
        dbContext.CandidateSearchCredentialBridges.RemoveRange(dbContext.CandidateSearchCredentialBridges);
        dbContext.CandidateSearchGeographyBridges.RemoveRange(dbContext.CandidateSearchGeographyBridges);
        dbContext.CandidateSearchRoleBridges.RemoveRange(dbContext.CandidateSearchRoleBridges);
        dbContext.CandidateSearchWorkPreferenceBridges.RemoveRange(dbContext.CandidateSearchWorkPreferenceBridges);
        dbContext.CandidateSearchProjections.RemoveRange(dbContext.CandidateSearchProjections);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task AddRangeAsync(
        IReadOnlyList<CandidateSearchProjection> projections,
        CancellationToken cancellationToken = default)
    {
        await dbContext.CandidateSearchProjections.AddRangeAsync(projections, cancellationToken);
    }

    public async Task<IReadOnlyList<CandidateSearchProjection>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await dbContext.CandidateSearchProjections
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
