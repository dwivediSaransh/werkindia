using System;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E10.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E10;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E10;

public sealed class EfRecruitingRelationshipStageRepository(AppDbContext db) : IRecruitingRelationshipStageRepository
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

    public async Task<bool> CandidateExistsAsync(
        Guid candidateProfileId,
        CancellationToken ct = default)
    {
        return await db.CandidateProfiles
            .AsNoTracking()
            .AnyAsync(c => c.Id == candidateProfileId, ct);
    }

    public async Task<JobPosting?> GetJobPostingAsync(
        Guid jobPostingId,
        CancellationToken ct = default)
    {
        return await db.JobPostings
            .AsNoTracking()
            .FirstOrDefaultAsync(j => j.Id == jobPostingId, ct);
    }

    public async Task<bool> IsUserOrganisationMemberAsync(
        Guid organisationId,
        Guid userAccountId,
        CancellationToken ct = default)
    {
        return await db.OrganisationMemberships
            .AsNoTracking()
            .AnyAsync(m => m.OrganisationId == organisationId && m.UserAccountId == userAccountId, ct);
    }

    public async Task SaveRelationshipAsync(
        EmployerCandidateRelationship relationship,
        bool isNew,
        CancellationToken ct = default)
    {
        if (isNew)
        {
            await db.EmployerCandidateRelationships.AddAsync(relationship, ct);
        }

        await db.SaveChangesAsync(ct);
    }
}
