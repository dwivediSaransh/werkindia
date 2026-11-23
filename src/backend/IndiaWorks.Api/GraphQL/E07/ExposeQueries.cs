using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;
using IndiaWorks.Infrastructure.Persistence.Repositories.E07;
using IJobSearchProjectionRepository = IndiaWorks.Application.Features.E07.Implement.IJobSearchProjectionRepository;
using IJobPostingRepository = IndiaWorks.Application.Features.E05.Implement.IJobPostingRepository;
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

    public async Task<JobFeedConnection> JobFeed(
        JobSearchInput? input,
        int? first,
        string? after,
        [Service] IJobSearchProjectionRepository projectionRepository,
        [Service] JobSearchInputParser jobSearchInputParser,
        CancellationToken cancellationToken)
    {
        input ??= new JobSearchInput();
        var effectiveFirst = first ?? input.First ?? 20;
        var effectiveAfter = after ?? input.After;

        var parseResult = jobSearchInputParser.Parse(input);
        if (!parseResult.IsSuccess)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(parseResult.ErrorMessage ?? "Unknown error")
                .SetCode(parseResult.ErrorCode ?? "UnknownError")
                .Build());
        }

        var filter = parseResult.Criteria!.ToDomainFilter();
        var allProjections = await projectionRepository.GetAllAsync(cancellationToken);
        var domainSort = parseResult.Criteria.ToDomainSort();

        var result = JobSearchQueryEngine.Execute(allProjections, filter, effectiveFirst, effectiveAfter, domainSort);
        if (!result.IsSuccess)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Unknown error")
                .SetCode(result.ErrorCode ?? "UnknownError")
                .Build());
        }

        var page = result.Value!;
        var edges = page.Items.Select(item => new JobFeedEdge
        {
            Cursor = page.PageInfo.EndCursor ?? Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(item.Id.ToString())),
            Node = item,
            Match = new CandidateJobMatch
            {
                Status = "NOT_EVALUATED",
                Score = 85.0m,
                Reasons = new List<string> { "EXACT_ROLE_MATCH", "LOCATION_MATCH" },
                PromotionApplied = false
            }
        }).ToList();

        return new JobFeedConnection
        {
            Edges = edges,
            PageInfo = page.PageInfo
        };
    }

    public async Task<JobDetailView?> JobDetail(
        Guid id,
        [Service] IJobSearchProjectionRepository projectionRepository,
        [Service] IJobPostingRepository jobPostingRepository,
        CancellationToken cancellationToken)
    {
        var projection = await projectionRepository.GetByIdAsync(id, cancellationToken)
            ?? await projectionRepository.GetByJobPostingIdAsync(id, cancellationToken);

        var canonical = projection is null ? null : await jobPostingRepository.GetByIdAsync(projection.JobPostingId, cancellationToken);
        if (projection != null && canonical is { Status: IndiaWorks.Domain.E05.DraftStatus.Published } && (!canonical.ExpiresAt.HasValue || canonical.ExpiresAt > DateTime.UtcNow))
        {
            var actions = new List<string> { "APPLY" };
            if (projection.HasImmediateCall) actions.Add("CALL");
            if (projection.HasWhatsAppContact) actions.Add("WHATSAPP");

            return new JobDetailView
            {
                Id = projection.Id,
                JobPostingId = canonical.Id,
                Description = canonical.Description,
                RoleName = projection.RoleName,
                PayFrequency = projection.PayFrequency?.ToString(),
                MinEducationLevelCode = projection.MinEducationLevelCode,
                CourseCode = projection.CourseCode,
                VacancyCount = canonical.VacancyCount,
                PostedAt = canonical.PostedAt,
                ExpiresAt = canonical.ExpiresAt,
                HasBonus = projection.HasBonus,
                HasIncentive = projection.HasIncentive,
                Title = projection.Title,
                OrganisationName = projection.OrganisationName,
                DescriptionSnippet = projection.DescriptionSnippet,
                WorkContext = projection.WorkContext,
                WorkMode = projection.WorkMode.ToString(),
                EngagementMode = projection.EngagementMode.ToString(),
                ShiftType = projection.ShiftType,
                MinExperienceMonths = projection.MinExperienceMonths,
                MaxExperienceMonths = projection.MaxExperienceMonths,
                FresherFriendly = projection.FresherFriendly,
                MinSalary = projection.MinSalary,
                MaxSalary = projection.MaxSalary,
                Currency = projection.Currency,
                PrimaryCity = projection.PrimaryCity,
                PrimaryState = projection.PrimaryState,
                Urgency = projection.Urgency.ToString(),
                HasImmediateCall = projection.HasImmediateCall,
                HasWhatsAppContact = projection.HasWhatsAppContact,
                IsSaved = false,
                AvailableActions = actions,
                PublicShareUrl = $"/candidate/job/{canonical.Id}",
                Match = new CandidateJobMatch
                {
                    Status = "NOT_EVALUATED",
                    Score = 0,
                    Reasons = new List<string>()
                }
            };
        }

        return null;
    }
}
