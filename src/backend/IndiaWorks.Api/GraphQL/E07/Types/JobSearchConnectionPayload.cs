using HotChocolate;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Domain.E07;

namespace IndiaWorks.Api.GraphQL.E07.Types;

[GraphQLName("JobSearchResultPage")]
public sealed class JobSearchConnectionPayload(JobSearchResultPage page, JobSearchCriteria criteria, DateTime nowUtc)
{
    public IReadOnlyList<JobSearchReadModel> Items => page.Items;
    public IReadOnlyList<JobSearchResultEdge> Edges => page.Edges ?? [];
    public int TotalCount => page.TotalCount;
    public JobSearchPageInfo PageInfo => page.PageInfo;

    public Task<JobSearchFacetCounts> GetFacetCountsAsync([Service] IJobSearchReadStore store, CancellationToken cancellationToken) =>
        store.FacetsAsync(criteria, nowUtc, cancellationToken);
}
