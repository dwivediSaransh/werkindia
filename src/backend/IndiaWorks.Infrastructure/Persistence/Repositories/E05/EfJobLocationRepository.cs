using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E05;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E05;

public sealed class EfJobLocationRepository(AppDbContext dbContext, IJobPublicationStore publicationStore)
    : IJobLocationRepository, IJobDraftLocationStore
{
    public Task<T> WithOrganisationLockAsync<T>(Guid organisationId, Func<Task<T>> action, CancellationToken cancellationToken)
        => publicationStore.WithOrganisationLockAsync(organisationId, action, cancellationToken);

    public async Task<bool> AreAuthoringGeographiesAsync(IReadOnlyList<Guid> geographyIds, CancellationToken cancellationToken)
    {
        var count = await dbContext.Geographies.CountAsync(geography =>
            geographyIds.Contains(geography.Id) &&
            (geography.Type == GeographyType.City || geography.Type == GeographyType.Locality || geography.Type == GeographyType.Pin),
            cancellationToken);
        return count == geographyIds.Count;
    }

    public Task LoadLocationsAsync(JobPosting job, CancellationToken cancellationToken)
        => dbContext.Entry(job).Collection(posting => posting.JobLocations).LoadAsync(cancellationToken);

    public async Task AddAsync(JobLocation jobLocation, CancellationToken cancellationToken = default)
    {
        await dbContext.JobLocations.AddAsync(jobLocation, cancellationToken);
    }

    public async Task<JobLocation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.JobLocations.FindAsync(new object[] { id }, cancellationToken);
    }

    public async Task<IReadOnlyList<JobLocation>> GetByJobPostingIdAsync(
        Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        return await dbContext.JobLocations
            .Where(l => l.JobPostingId == jobPostingId)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
