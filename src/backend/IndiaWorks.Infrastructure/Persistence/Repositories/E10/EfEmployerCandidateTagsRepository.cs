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

public sealed class EfEmployerCandidateTagsRepository(AppDbContext db) : IEmployerCandidateTagsRepository
{
    public async Task<EmployerCandidateTag?> GetTagByIdAsync(Guid tagId, CancellationToken ct = default)
    {
        return await db.EmployerCandidateTags.FirstOrDefaultAsync(t => t.Id == tagId, ct);
    }

    public async Task<EmployerCandidateTag?> GetTagByNameAsync(Guid organisationId, string name, CancellationToken ct = default)
    {
        return await db.EmployerCandidateTags
            .FirstOrDefaultAsync(t => t.OrganisationId == organisationId && t.Name == name, ct);
    }

    public async Task<IReadOnlyList<EmployerCandidateTag>> GetTagsByOrganisationAsync(Guid organisationId, CancellationToken ct = default)
    {
        return await db.EmployerCandidateTags
            .AsNoTracking()
            .Where(t => t.OrganisationId == organisationId)
            .OrderBy(t => t.Name)
            .ToListAsync(ct);
    }

    public async Task<EmployerCandidateRelationship?> GetRelationshipByIdAsync(Guid relationshipId, CancellationToken ct = default)
    {
        return await db.EmployerCandidateRelationships
            .Include(r => r.TagAssignments)
            .FirstOrDefaultAsync(r => r.Id == relationshipId, ct);
    }

    public async Task<EmployerCandidateRelationship?> GetRelationshipAsync(Guid organisationId, Guid candidateProfileId, CancellationToken ct = default)
    {
        return await db.EmployerCandidateRelationships
            .Include(r => r.TagAssignments)
            .FirstOrDefaultAsync(r => r.OrganisationId == organisationId && r.CandidateProfileId == candidateProfileId, ct);
    }

    public async Task<OrganisationMembership?> GetMembershipAsync(Guid organisationId, Guid userAccountId, CancellationToken ct = default)
    {
        return await db.OrganisationMemberships
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.OrganisationId == organisationId && m.UserAccountId == userAccountId, ct);
    }

    public async Task SaveTagAsync(EmployerCandidateTag tag, CancellationToken ct = default)
    {
        await db.EmployerCandidateTags.AddAsync(tag, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task SaveRelationshipAssignmentAsync(
        EmployerCandidateRelationship relationship,
        EmployerCandidateTagAssignment assignment,
        CancellationToken ct = default)
    {
        var existingAssignment = await db.EmployerCandidateTagAssignments
            .FirstOrDefaultAsync(a => a.EmployerCandidateRelationshipId == assignment.EmployerCandidateRelationshipId &&
                                      a.EmployerCandidateTagId == assignment.EmployerCandidateTagId, ct);

        if (existingAssignment == null)
        {
            await db.EmployerCandidateTagAssignments.AddAsync(assignment, ct);
        }

        await db.SaveChangesAsync(ct);
    }

    public async Task RemoveRelationshipAssignmentAsync(
        EmployerCandidateRelationship relationship,
        Guid tagId,
        CancellationToken ct = default)
    {
        var assignment = await db.EmployerCandidateTagAssignments
            .FirstOrDefaultAsync(a => a.EmployerCandidateRelationshipId == relationship.Id &&
                                      a.EmployerCandidateTagId == tagId, ct);

        if (assignment != null)
        {
            db.EmployerCandidateTagAssignments.Remove(assignment);
            await db.SaveChangesAsync(ct);
        }
    }
}
