using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using IndiaWorks.Application.Features.E08.Implement;
using IndiaWorks.Domain.E08;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E08;

public sealed class EfCandidateApplicationRepository(AppDbContext dbContext) : ICandidateApplicationRepository
{
    public async Task<CandidateApplication?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return await dbContext.CandidateApplications
            .Include(x => x.Snapshot)
            .Include(x => x.RequirementAnswers)
            .Include(x => x.Events)
            .Include(x => x.JobPosting)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
    }

    public async Task<CandidateApplication?> GetByCandidateAndJobAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken ct = default)
    {
        return await dbContext.CandidateApplications
            .Include(x => x.Snapshot)
            .Include(x => x.RequirementAnswers)
            .Include(x => x.Events)
            .FirstOrDefaultAsync(x => x.CandidateProfileId == candidateProfileId && x.JobPostingId == jobPostingId, ct);
    }

    public async Task<bool> HasAppliedAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken ct = default)
    {
        return await dbContext.CandidateApplications
            .AnyAsync(x => x.CandidateProfileId == candidateProfileId && x.JobPostingId == jobPostingId, ct);
    }

    public async Task<IReadOnlyList<CandidateApplication>> GetByCandidateProfileIdAsync(Guid candidateProfileId, int skip, int take, CancellationToken ct = default)
    {
        return await dbContext.CandidateApplications
            .Include(x => x.JobPosting)
            .Include(x => x.Events)
            .Where(x => x.CandidateProfileId == candidateProfileId)
            .OrderByDescending(x => x.AppliedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);
    }

    public async Task<int> CountByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken ct = default)
    {
        return await dbContext.CandidateApplications
            .CountAsync(x => x.CandidateProfileId == candidateProfileId, ct);
    }

    public async Task AddAsync(CandidateApplication application, CancellationToken ct = default)
    {
        await dbContext.CandidateApplications.AddAsync(application, ct);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        await dbContext.SaveChangesAsync(ct);
    }
}
