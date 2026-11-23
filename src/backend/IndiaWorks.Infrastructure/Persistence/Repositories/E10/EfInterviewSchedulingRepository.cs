using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E10.Implement;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E10;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E10;

public sealed class EfInterviewSchedulingRepository(AppDbContext db) : IInterviewSchedulingRepository
{
    public async Task<Interview?> GetByIdAsync(Guid interviewId, CancellationToken ct = default)
    {
        return await db.Interviews
            .FirstOrDefaultAsync(i => i.Id == interviewId, ct);
    }

    public async Task<IReadOnlyList<Interview>> GetByApplicationIdAsync(Guid applicationId, CancellationToken ct = default)
    {
        return await db.Interviews
            .AsNoTracking()
            .Where(i => i.CandidateApplicationId == applicationId)
            .OrderBy(i => i.ScheduledStartAt)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Interview>> GetByOrganisationIdAsync(Guid organisationId, CancellationToken ct = default)
    {
        return await db.Interviews
            .AsNoTracking()
            .Where(i => i.OrganisationId == organisationId)
            .OrderBy(i => i.ScheduledStartAt)
            .ToListAsync(ct);
    }

    public async Task<CandidateApplication?> GetApplicationWithJobAsync(Guid applicationId, CancellationToken ct = default)
    {
        return await db.CandidateApplications
            .Include(a => a.JobPosting)
            .FirstOrDefaultAsync(a => a.Id == applicationId, ct);
    }

    public async Task<bool> IsUserOrganisationMemberAsync(Guid organisationId, Guid userAccountId, CancellationToken ct = default)
    {
        return await db.OrganisationMemberships
            .AsNoTracking()
            .AnyAsync(m => m.OrganisationId == organisationId && m.UserAccountId == userAccountId, ct);
    }

    public async Task AddAsync(Interview interview, CancellationToken ct = default)
    {
        await db.Interviews.AddAsync(interview, ct);
    }

    public Task UpdateAsync(Interview interview, CancellationToken ct = default)
    {
        db.Interviews.Update(interview);
        return Task.CompletedTask;
    }

    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        await db.SaveChangesAsync(ct);
    }
}
