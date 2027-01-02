using System.Data;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E07;
using IndiaWorks.Infrastructure.Persistence.Repositories.E05;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E07;

public sealed class EfJobSearchRebuildStore(AppDbContext db) : IJobSearchRebuildStore
{
    public async Task<RebuildJobSearchProjectionsResult> InTransactionAsync(
        Func<Task<RebuildJobSearchProjectionsResult>> rebuild, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var result = await rebuild();
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<IReadOnlyList<JobSearchRebuildSource>> ReadPageAsync(
        DateTime? sinceUtc, DateTime throughUtc, Guid? afterId, int batchSize, CancellationToken cancellationToken)
    {
        var query = db.JobPostings.AsNoTracking();
        if (sinceUtc is { } since)
        {
            query = query.Select(job => new
                {
                    Job = job,
                    ChangedAt = job.LastRefreshedAt > (job.UpdatedAt ?? job.PostedAt ?? job.CreatedAt)
                        ? job.LastRefreshedAt
                        : job.UpdatedAt ?? job.PostedAt ?? job.CreatedAt
                })
                .Where(row => row.ChangedAt >= since && row.ChangedAt < throughUtc)
                .Select(row => row.Job);
        }
        else
        {
            query = query.Where(job => job.Status == DraftStatus.Published);
        }

        if (afterId is { } cursor)
            query = query.Where(job => job.Id.CompareTo(cursor) > 0);

        var postings = await EfJobPostingRepository.IncludeGeographyHierarchy(query.OrderBy(job => job.Id).Take(batchSize))
            .Include(job => job.JobPostingRole).ThenInclude(role => role.Role).ThenInclude(r => r.JobFamily)
            .Include(job => job.JobPostingRole).ThenInclude(role => role.Specialisation)
            .Include(job => job.JobPostingRole).ThenInclude(role => role.WorkContext)
            .Include(job => job.JobExperienceRequirements)
            .Include(job => job.JobEducationRequirements)
            .Include(job => job.JobSkillRequirements).ThenInclude(requirement => requirement.Skill)
            .Include(job => job.JobLanguageRequirements)
            .Include(job => job.JobCredentialRequirements).ThenInclude(requirement => requirement.CredentialType)
            .Include(job => job.JobAssetRequirements).ThenInclude(requirement => requirement.AssetType)
            .Include(job => job.JobBenefits).ThenInclude(benefit => benefit.BenefitType)
            .Include(job => job.JobContactWindows)
            .AsSplitQuery().ToListAsync(cancellationToken);
        if (postings.Count == 0) return [];

        var organisationIds = postings.Select(job => job.OrganisationId).Distinct().ToArray();
        var organisations = await db.Organisations.Where(org => organisationIds.Contains(org.Id))
            .Select(org => new { org.Id, org.LegalName, org.VerificationStatus, org.Nic2025Code, org.Sector, org.EmployeeBand })
            .ToDictionaryAsync(org => org.Id, cancellationToken);
        var jobIds = postings.Select(job => job.Id).ToArray();
        var compensation = await db.CompensationPackages.AsNoTracking().Where(pay => jobIds.Contains(pay.JobPostingId))
            .ToDictionaryAsync(pay => pay.JobPostingId, cancellationToken);

        return postings.Select(job =>
        {
            var org = organisations[job.OrganisationId];
            var pay = compensation.GetValueOrDefault(job.Id);
            return new JobSearchRebuildSource(job, org.LegalName, org.VerificationStatus == VerificationStatus.Verified,
                org.Nic2025Code, org.Sector?.ToString(), org.EmployeeBand, pay);
        }).ToArray();
    }

    public Task ClearAsync(CancellationToken cancellationToken) => db.JobSearchProjections.ExecuteDeleteAsync(cancellationToken);

    public async Task WritePageAsync(IReadOnlyList<JobSearchProjection> projections, IReadOnlyList<Guid> replaceJobIds,
        CancellationToken cancellationToken)
    {
        if (replaceJobIds.Count > 0)
            await db.JobSearchProjections.Where(row => replaceJobIds.Contains(row.JobPostingId)).ExecuteDeleteAsync(cancellationToken);

        db.JobSearchProjections.AddRange(projections);
        await db.SaveChangesAsync(cancellationToken);
        db.ChangeTracker.Clear();
    }
}
