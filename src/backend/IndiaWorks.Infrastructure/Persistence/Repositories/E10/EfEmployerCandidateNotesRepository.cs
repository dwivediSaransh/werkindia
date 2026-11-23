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

public sealed class EfEmployerCandidateNotesRepository(AppDbContext db) : IEmployerCandidateNotesRepository
{
    public async Task<EmployerCandidateRelationship?> GetRelationshipByIdAsync(
        Guid relationshipId,
        CancellationToken ct = default)
    {
        return await db.EmployerCandidateRelationships
            .FirstOrDefaultAsync(r => r.Id == relationshipId, ct);
    }

    public async Task<EmployerCandidateRelationship?> GetRelationshipAsync(
        Guid organisationId,
        Guid candidateProfileId,
        CancellationToken ct = default)
    {
        return await db.EmployerCandidateRelationships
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

    public async Task<IReadOnlyList<EmployerCandidateNote>> GetNotesAsync(
        Guid relationshipId,
        CancellationToken ct = default)
    {
        return await db.EmployerCandidateNotes
            .AsNoTracking()
            .Where(n => n.EmployerCandidateRelationshipId == relationshipId)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task SaveNoteAsync(
        EmployerCandidateRelationship relationship,
        EmployerCandidateNote note,
        CancellationToken ct = default)
    {
        var entry = db.Entry(note);
        if (entry.State == EntityState.Detached)
        {
            await db.EmployerCandidateNotes.AddAsync(note, ct);
        }

        await db.SaveChangesAsync(ct);
    }
}
