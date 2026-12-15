using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using IndiaWorks.Application.Features.E08.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E08;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E08;

public sealed class EfJobContactPolicyRepository(AppDbContext dbContext) : IJobContactPolicyRepository
{
    public async Task<JobPosting?> GetJobPostingAsync(Guid jobPostingId, CancellationToken ct = default)
    {
        return await dbContext.JobPostings
            .Include(x => x.JobContactWindows)
            .FirstOrDefaultAsync(x => x.Id == jobPostingId, ct);
    }

    public async Task<JobContactWindow?> GetContactWindowAsync(Guid jobPostingId, CancellationToken ct = default)
    {
        return await dbContext.JobContactWindows
            .FirstOrDefaultAsync(x => x.JobPostingId == jobPostingId, ct);
    }

    public async Task<bool> HasActiveApplicationAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken ct = default)
    {
        return await dbContext.CandidateApplications
            .AnyAsync(x => x.CandidateProfileId == candidateProfileId
                        && x.JobPostingId == jobPostingId
                        && x.Status != ApplicationStatus.Withdrawn
                        && x.Status != ApplicationStatus.Rejected, ct);
    }

    public Task<bool> IsCandidateOrEmployerBlockedAsync(Guid candidateProfileId, Guid organisationId, CancellationToken ct = default)
    {
        // Currently no block rows active by default; hooks into candidate consent/block rules
        return Task.FromResult(false);
    }

    public async Task RecordContactEventAsync(CandidateContactEvent contactEvent, CancellationToken ct = default)
    {
        await dbContext.CandidateContactEvents.AddAsync(contactEvent, ct);
        await dbContext.SaveChangesAsync(ct);
    }
}
