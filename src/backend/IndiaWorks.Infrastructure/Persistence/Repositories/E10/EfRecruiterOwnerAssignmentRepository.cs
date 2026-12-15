using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E10.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E10;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E10;

public sealed class EfRecruiterOwnerAssignmentRepository(AppDbContext db) : IRecruiterOwnerAssignmentRepository
{
    public async Task<EmployerCandidateRelationship?> GetRelationshipAsync(
        Guid organisationId,
        Guid candidateProfileId,
        CancellationToken ct = default)
    {
        return await db.EmployerCandidateRelationships
            .Include(r => r.LinkedJobs)
            .FirstOrDefaultAsync(r => r.OrganisationId == organisationId && r.CandidateProfileId == candidateProfileId, ct);
    }

    public async Task<OrganisationMembership?> GetMembershipAsync(
        Guid organisationId,
        Guid userAccountId,
        CancellationToken ct = default)
    {
        return await db.OrganisationMemberships
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.OrganisationId == organisationId && m.UserAccountId == userAccountId, ct);
    }

    public async Task<IReadOnlyList<EmployerCandidateRelationship>> GetRelationshipsByOwnerAsync(
        Guid organisationId,
        Guid ownerUserAccountId,
        CancellationToken ct = default)
    {
        return await db.EmployerCandidateRelationships
            .Include(r => r.LinkedJobs)
            .Where(r => r.OrganisationId == organisationId && r.OwnerUserAccountId == ownerUserAccountId)
            .ToListAsync(ct);
    }

    public async Task SaveRelationshipAsync(
        EmployerCandidateRelationship relationship,
        CancellationToken ct = default)
    {
        await db.SaveChangesAsync(ct);
    }

    public async Task SaveRelationshipsAsync(
        IEnumerable<EmployerCandidateRelationship> relationships,
        CancellationToken ct = default)
    {
        await db.SaveChangesAsync(ct);
    }
}
