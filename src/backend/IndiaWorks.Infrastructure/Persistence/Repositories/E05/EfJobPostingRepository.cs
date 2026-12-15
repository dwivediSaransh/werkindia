using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E05;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E05;

public sealed class EfJobPostingRepository(AppDbContext dbContext) : IJobPostingRepository
{
    public async Task<IReadOnlyList<EmployerJobSummary>> GetEmployerJobsAsync(Guid organisationId, CancellationToken cancellationToken = default)
    {
        return await dbContext.JobPostings.AsNoTracking()
            .Where(job => job.OrganisationId == organisationId)
            .OrderByDescending(job => job.CreatedAt).ThenBy(job => job.Id).Take(100)
            .Select(job => new EmployerJobSummary(job.Id, job.Title, job.Status.ToString(), job.VacancyCount,
                dbContext.CandidateApplications.Count(application => application.JobPostingId == job.Id), job.CreatedAt, job.UpdatedAt))
            .ToListAsync(cancellationToken);
    }
    public async Task AddAsync(JobPosting jobPosting, CancellationToken cancellationToken = default)
    {
        await dbContext.JobPostings.AddAsync(jobPosting, cancellationToken);
    }

    public async Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.JobPostings
            .Include(x => x.JobCredentialRequirements).Include(x => x.JobEducationRequirements)
            .Include(x => x.JobSkillRequirements).Include(x => x.JobLanguageRequirements)
            .Include(x => x.JobScreeningQuestions).AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<JobPosting>> GetPublishedPostingsAsync(DateTime? sinceUtc = null, int limit = 1000, CancellationToken cancellationToken = default)
    {
        var query = dbContext.JobPostings
            .Include(x => x.JobPostingRole)
            .Include(x => x.JobLocations)
            .Include(x => x.JobExperienceRequirements)
            .Include(x => x.JobSkillRequirements)
            .Include(x => x.JobLanguageRequirements)
            .Include(x => x.JobCredentialRequirements)
            .Include(x => x.JobAssetRequirements)
            .Include(x => x.JobBenefits)
            .Include(x => x.JobContactWindows)
            .Where(x => x.Status == DraftStatus.Published);

        if (sinceUtc.HasValue)
        {
            query = query.Where(x => (x.UpdatedAt ?? x.PostedAt ?? x.CreatedAt) >= sinceUtc.Value);
        }

        return await query
            .OrderBy(x => x.UpdatedAt ?? x.PostedAt ?? x.CreatedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
