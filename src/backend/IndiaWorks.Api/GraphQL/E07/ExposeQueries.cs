using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;
using IndiaWorks.Infrastructure.Persistence.Repositories.E07;
using IJobSearchProjectionRepository = IndiaWorks.Application.Features.E07.Implement.IJobSearchProjectionRepository;
using JobSearchInput = IndiaWorks.Application.Features.E07.Implement.JobSearchInput;
using JobSearchInputParser = IndiaWorks.Application.Features.E07.Implement.JobSearchInputParser;
using IndiaWorks.Api.GraphQL.E07.Types;

namespace IndiaWorks.Api.GraphQL.E07;

[ExtendObjectType(OperationTypeNames.Query)]
public sealed class JobSearchQueries
{
    public async Task<JobSearchResultPage> JobSearch(
        JobSearchInput input,
        [Service] IJobSearchProjectionRepository projectionRepository,
        [Service] JobSearchInputParser jobSearchInputParser,
        CancellationToken cancellationToken)
    {
        var parseResult = jobSearchInputParser.Parse(input);
        if (!parseResult.IsSuccess)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(parseResult.ErrorMessage ?? "Unknown error")
                .SetCode(parseResult.ErrorCode ?? "UnknownError")
                .Build());
        }
        var criteria = parseResult.Criteria!;

        // Convert criteria to JobSearchFilter (domain layer)
        var filter = criteria.ToDomainFilter();

        // Get all projections
        var allProjections = await projectionRepository.GetAllAsync(cancellationToken);

        // Map sort from application layer to domain layer
        var domainSort = criteria.ToDomainSort();

        var result = JobSearchQueryEngine.Execute(allProjections, filter, input.First ?? 20, input.After, domainSort);

        if (!result.IsSuccess)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Unknown error")
                .SetCode(result.ErrorCode ?? "UnknownError")
                .Build());
        }

        // For safety, ensure Value is not null (should never happen if IsSuccess is true)
        var page = result.Value ?? throw new GraphQLException(ErrorBuilder.New()
            .SetMessage("Unexpected null result")
            .SetCode("InternalError")
            .Build());

        return page;
    }

    public async Task<JobSearchFacetsPayload> JobSearchFacets(
        JobSearchInput input,
        [Service] IJobSearchProjectionRepository projectionRepository,
        [Service] JobSearchInputParser jobSearchInputParser,
        CancellationToken cancellationToken)
    {
        var parseResult = jobSearchInputParser.Parse(input);
        if (!parseResult.IsSuccess)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(parseResult.ErrorMessage ?? "Unknown error")
                .SetCode(parseResult.ErrorCode ?? "UnknownError")
                .Build());
        }
        var criteria = parseResult.Criteria!;

        // Convert criteria to JobSearchFilter (domain layer)
        var filter = criteria.ToDomainFilter();

        // Get all projections
        var allProjections = await projectionRepository.GetAllAsync(cancellationToken);

        // Map sort from application layer to domain layer
        var domainSort = criteria.ToDomainSort();

        var result = JobSearchQueryEngine.Execute(allProjections, filter, input.First ?? 20, input.After, domainSort);

        if (!result.IsSuccess)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Unknown error")
                .SetCode(result.ErrorCode ?? "UnknownError")
                .Build());
        }

        // For safety, ensure Value is not null (should never happen if IsSuccess is true)
        var page = result.Value ?? throw new GraphQLException(ErrorBuilder.New()
            .SetMessage("Unexpected null result")
            .SetCode("InternalError")
            .Build());

        var counts = page.FacetCounts ?? new JobSearchFacetCounts
        {
            RoleIds = new Dictionary<Guid, int>(),
            SpecialisationIds = new Dictionary<Guid, int>(),
            WorkModes = new Dictionary<WorkMode, int>(),
            EngagementModes = new Dictionary<EngagementMode, int>(),
            EducationLevelCounts = new Dictionary<string, int>(),
            ExperienceBucketCounts = new Dictionary<string, int>(),
            CourseCodeCounts = new Dictionary<string, int>()
        };

        return JobSearchFacetsPayload.FromDomain(counts);
    }
}