using IndiaWorks.Domain.E07;

namespace IndiaWorks.Application.Features.E07.Implement;

public interface IJobSearchReadStore
{
    Task<JobSearchEngineResult> SearchAsync(JobSearchCriteria criteria, DateTime nowUtc, CancellationToken cancellationToken);
    Task<JobSearchFacetCounts> FacetsAsync(JobSearchCriteria criteria, DateTime nowUtc, CancellationToken cancellationToken);
}
