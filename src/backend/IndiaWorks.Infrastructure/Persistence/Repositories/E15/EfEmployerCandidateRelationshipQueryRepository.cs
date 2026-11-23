using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E15.Implement;
using IndiaWorks.Domain.E10;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E15;

/// <summary>
/// EF Core implementation of <see cref="IEmployerCandidateRelationshipQueryRepository"/>.
///
/// Loads every requested relationship in a single query so GraphQL resolvers can
/// batch relationship-heavy reads without N+1 queries.
/// </summary>
public sealed class EfEmployerCandidateRelationshipQueryRepository(AppDbContext db) : IEmployerCandidateRelationshipQueryRepository
{
    public async Task<IReadOnlyDictionary<RelationshipKey, EmployerCandidateRelationship>> GetRelationshipsAsync(
        IEnumerable<RelationshipKey> keys,
        CancellationToken ct = default)
    {
        if (keys == null)
        {
            throw new ArgumentNullException(nameof(keys));
        }

        var keyList = keys.ToList();
        var relationships = await db.EmployerCandidateRelationships
            .AsNoTracking()
            .Where(r => keyList.Any(k => k.OrganisationId == r.OrganisationId && k.CandidateProfileId == r.CandidateProfileId))
            .ToListAsync(ct);

        return relationships.ToDictionary(r => new RelationshipKey(r.OrganisationId, r.CandidateProfileId));
    }
}
