using IndiaWorks.Application.Features.E16.Ports;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E16;

public sealed class EfAcquisitionDirectoryReaders(AppDbContext db) : IJobMarketReader, ICandidateDirectory, IOrganisationDirectory
{
    public async Task<JobMarketInfo?> GetJobMarketAsync(Guid jobPostingId, CancellationToken ct)
    {
        var job = await db.JobPostings
            .Include(j => j.JobLocations)
            .ThenInclude(l => l.Geography)
            .AsNoTracking()
            .FirstOrDefaultAsync(j => j.Id == jobPostingId, ct);

        if (job is null)
        {
            return null;
        }

        var location = job.GetPrimaryLocation();
        var countryCode = location?.GeographyId is { } geographyId
            ? await ResolveCountryCodeAsync(geographyId, ct)
            : null;

        return new JobMarketInfo(
            job.Id,
            job.Status,
            countryCode ?? string.Empty,
            location?.GeographyId,
            job.PostedAt);
    }

    public Task<bool> ExistsActiveAsync(Guid candidateProfileId, CancellationToken ct)
    {
        return db.CandidateProfiles.AnyAsync(
            c => c.Id == candidateProfileId && c.ProfileStatus == CandidateProfileStatus.Active,
            ct);
    }

    public Task<bool> ExistsAsync(Guid organisationId, CancellationToken ct)
    {
        return db.Organisations.AnyAsync(o => o.Id == organisationId, ct);
    }

    private async Task<string?> ResolveCountryCodeAsync(Guid geographyId, CancellationToken ct)
    {
        var current = await db.Geographies.AsNoTracking().FirstOrDefaultAsync(g => g.Id == geographyId, ct);
        while (current?.ParentId is { } parentId)
        {
            current = await db.Geographies.AsNoTracking().FirstOrDefaultAsync(g => g.Id == parentId, ct);
        }

        return current?.Code;
    }
}
