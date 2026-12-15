using System;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E10.Synchronize;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E10;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E10;

public sealed class EfApplicationCrmSynchronizationRepository(AppDbContext db) : IApplicationCrmSynchronizationRepository
{
    public async Task<CandidateApplication?> GetApplicationWithEventsAndJobAsync(Guid applicationId, CancellationToken ct = default)
    {
        return await db.CandidateApplications
            .Include(a => a.JobPosting)
            .Include(a => a.Events)
            .FirstOrDefaultAsync(a => a.Id == applicationId, ct);
    }

    public async Task<EmployerCandidateRelationship?> GetRelationshipAsync(Guid organisationId, Guid candidateProfileId, CancellationToken ct = default)
    {
        return await db.EmployerCandidateRelationships
            .Include(r => r.LinkedJobs)
            .FirstOrDefaultAsync(r => r.OrganisationId == organisationId && r.CandidateProfileId == candidateProfileId, ct);
    }

    public async Task<bool> IsUserOrganisationMemberAsync(Guid organisationId, Guid userAccountId, CancellationToken ct = default)
    {
        return await db.OrganisationMemberships
            .AsNoTracking()
            .AnyAsync(m => m.OrganisationId == organisationId && m.UserAccountId == userAccountId, ct);
    }

    public async Task AddRelationshipAsync(EmployerCandidateRelationship relationship, CancellationToken ct = default)
    {
        await db.EmployerCandidateRelationships.AddAsync(relationship, ct);
    }

    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        await db.SaveChangesAsync(ct);
    }
}
