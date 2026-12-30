using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

public interface IJobDraftLocationStore
{
    Task<T> WithOrganisationLockAsync<T>(Guid organisationId, Func<Task<T>> action, CancellationToken cancellationToken);
    Task<bool> AreAuthoringGeographiesAsync(IReadOnlyList<Guid> geographyIds, CancellationToken cancellationToken);
    Task LoadLocationsAsync(JobPosting job, CancellationToken cancellationToken);
    Task AddAsync(JobLocation location, CancellationToken cancellationToken);
}
