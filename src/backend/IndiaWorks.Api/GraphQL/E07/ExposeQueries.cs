using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;
using IndiaWorks.Infrastructure.Persistence.Repositories.E07;
using IJobSearchProjectionRepository = IndiaWorks.Application.Features.E07.Implement.IJobSearchProjectionRepository;
using IJobPostingRepository = IndiaWorks.Application.Features.E05.Implement.IJobPostingRepository;
using IJobSearchReadStore = IndiaWorks.Application.Features.E07.Implement.IJobSearchReadStore;
using JobSearchCriteria = IndiaWorks.Application.Features.E07.Implement.JobSearchCriteria;
using JobSearchInput = IndiaWorks.Application.Features.E07.Implement.JobSearchInput;
using JobSearchInputParser = IndiaWorks.Application.Features.E07.Implement.JobSearchInputParser;
using IndiaWorks.Api.GraphQL.E07.Types;

namespace IndiaWorks.Api.GraphQL.E07;

[ExtendObjectType(OperationTypeNames.Query)]
public sealed class JobSearchQueries
{
    public async Task<JobSearchConnectionPayload> JobSearch(
        JobSearchInput input,
        int? first,
        string? after,
        [Service] IJobSearchReadStore store,
        [Service] JobSearchInputParser parser,
        [Service] TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var criteria = ParseSearch(input with { First = first ?? input.First, After = after ?? input.After }, parser, now);
        var result = await store.SearchAsync(criteria, now, cancellationToken);
        if (!result.IsSuccess)
            throw SearchError(result.ErrorCode, result.ErrorMessage);

        return new JobSearchConnectionPayload(result.Value!, criteria, now);
    }

    public async Task<JobSearchFacetsPayload> JobSearchFacets(
        JobSearchInput input,
        [Service] IJobSearchReadStore store,
        [Service] JobSearchInputParser parser,
        [Service] TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var criteria = ParseSearch(input, parser, now);
        var facets = await store.FacetsAsync(criteria, now, cancellationToken);
        return JobSearchFacetsPayload.FromDomain(facets, criteria);
    }

    private static JobSearchCriteria ParseSearch(JobSearchInput input, JobSearchInputParser parser, DateTime now)
    {
        if (input.LanguageIds is { Count: > 0 } || input.WorkplaceTags is { Count: > 0 })
            throw SearchError(JobSearchErrorCodes.InvalidFilter,
                "Use language codes for job search. Workplace tags are not supported.");

        var parsed = parser.Parse(input, now);
        return parsed.IsSuccess ? parsed.Criteria! : throw SearchError(parsed.ErrorCode, parsed.ErrorMessage);
    }

    private static GraphQLException SearchError(string? code, string? message) => new(ErrorBuilder.New()
        .SetCode(code ?? "INTERNAL_ERROR")
        .SetMessage(message ?? "Job search could not be completed.")
        .Build());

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
