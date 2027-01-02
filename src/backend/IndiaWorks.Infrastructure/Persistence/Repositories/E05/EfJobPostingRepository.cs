using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E05;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E05;

public sealed class EfJobPostingRepository(AppDbContext dbContext) : IJobPostingRepository, IJobDraftRequirementStore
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
        return await IncludeGeographyHierarchy(dbContext.JobPostings)
            .Include(x => x.JobPostingRole)
            .ThenInclude(x => x.Role).ThenInclude(r => r.JobFamily)
            .Include(x => x.JobPostingRole).ThenInclude(x => x.Specialisation)
            .Include(x => x.JobPostingRole).ThenInclude(x => x.WorkContext)
            .Include(x => x.JobCredentialRequirements).Include(x => x.JobEducationRequirements)
            .Include(x => x.JobSkillRequirements).Include(x => x.JobLanguageRequirements)
            .Include(x => x.JobScreeningQuestions).AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task LoadAsync(JobPosting job, DraftJobRequirementsInput patch, CancellationToken cancellationToken)
    {
        var entry = dbContext.Entry(job);
        if (patch.Experience is not null)
            await entry.Collection(row => row.JobExperienceRequirements).LoadAsync(cancellationToken);
        if (patch.Education is not null)
            await entry.Collection(row => row.JobEducationRequirements).LoadAsync(cancellationToken);
        if (patch.Languages is not null)
            await entry.Collection(row => row.JobLanguageRequirements).LoadAsync(cancellationToken);
        if (patch.Skills is not null)
            await entry.Collection(row => row.JobSkillRequirements).LoadAsync(cancellationToken);
        if (patch.Credentials is not null)
            await entry.Collection(row => row.JobCredentialRequirements).LoadAsync(cancellationToken);
        if (patch.Assets is not null)
            await entry.Collection(row => row.JobAssetRequirements).LoadAsync(cancellationToken);
    }

    public void TrackAdded(object requirement) => dbContext.Add(requirement);

    public async Task<IReadOnlyList<JobPosting>> GetPublishedPostingsAsync(DateTime? sinceUtc = null, int limit = 1000, CancellationToken cancellationToken = default)
    {
        var query = IncludeGeographyHierarchy(dbContext.JobPostings)
            .Include(x => x.JobPostingRole)
            .ThenInclude(x => x.Role).ThenInclude(r => r.JobFamily)
            .Include(x => x.JobPostingRole).ThenInclude(x => x.Specialisation)
            .Include(x => x.JobPostingRole).ThenInclude(x => x.WorkContext)
            .Include(x => x.JobExperienceRequirements)
            .Include(x => x.JobSkillRequirements)
            .Include(x => x.JobLanguageRequirements)
            .Include(x => x.JobCredentialRequirements)
            .Include(x => x.JobAssetRequirements)
            .Include(x => x.JobBenefits)
            .Include(x => x.JobContactWindows)
            .Where(x => x.Status == DraftStatus.Published)
            .AsSplitQuery();

        if (sinceUtc.HasValue)
        {
            query = query.Where(x => (x.UpdatedAt ?? x.PostedAt ?? x.CreatedAt) >= sinceUtc.Value);
        }

        return await query
            .OrderBy(x => x.UpdatedAt ?? x.PostedAt ?? x.CreatedAt)
            .ThenBy(x => x.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    internal static IQueryable<JobPosting> IncludeGeographyHierarchy(IQueryable<JobPosting> postings)
        => postings.Include(posting => posting.JobLocations)
            .ThenInclude(location => location.Geography)
            .ThenInclude(geography => geography!.Parent)
            .ThenInclude(geography => geography!.Parent)
            .ThenInclude(geography => geography!.Parent)
            .ThenInclude(geography => geography!.Parent)
            .ThenInclude(geography => geography!.Parent);

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
