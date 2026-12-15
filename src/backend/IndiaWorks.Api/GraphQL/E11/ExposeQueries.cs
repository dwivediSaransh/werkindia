using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Api.GraphQL.E10.Types;
using IndiaWorks.Api.GraphQL.E11.Types;
using IndiaWorks.Application.Features.E11.Add;
using IndiaWorks.Application.Features.E11.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E11;
using Microsoft.AspNetCore.Http;

namespace IndiaWorks.Api.GraphQL.E11;

[ExtendObjectType(OperationTypeNames.Query)]
public sealed class CandidateSearchQueries
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CandidateSearchQueries(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<CandidateSearchConnection> CandidateSearch(
        Guid organisationId,
        CandidateSearchInput input,
        int first = 20,
        string? after = null,
        [Service] CandidateSearchEntitlementService searchService = default!,
        CancellationToken ct = default)
    {
        if (organisationId == Guid.Empty)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("OrganisationId must not be empty.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        var callerId = ResolveCallerUserId(input.CallerUserAccountId);
        if (callerId == Guid.Empty)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("Unauthenticated or missing caller user account identifier.")
                .SetCode("FORBIDDEN")
                .Build());
        }

        if (first <= 0)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("First must be greater than zero.")
                .SetCode(CandidateSearchErrorCodes.InvalidFilter)
                .Build());
        }

        IReadOnlyCollection<WorkMode>? workModes = input.WorkModes?
            .Select(w => Enum.TryParse<WorkMode>(w, true, out var wm) ? wm : (WorkMode?)null)
            .Where(x => x.HasValue)
            .Select(x => x!.Value)
            .ToList();

        IReadOnlyCollection<EngagementMode>? engagementModes = input.EngagementModes?
            .Select(e => Enum.TryParse<EngagementMode>(e, true, out var em) ? em : (EngagementMode?)null)
            .Where(x => x.HasValue)
            .Select(x => x!.Value)
            .ToList();

        var sort = Enum.TryParse<CandidateSearchSort>(input.Sort, true, out var s) ? s : CandidateSearchSort.Experience;

        var request = new CandidateSearchRequest(
            OrganisationId: organisationId,
            UserAccountId: callerId,
            RoleIds: input.RoleIds,
            SpecialisationIds: input.SpecialisationIds,
            WorkModes: workModes,
            EngagementModes: engagementModes,
            City: input.City,
            State: input.State,
            GeographyId: input.GeographyId,
            MinExperienceMonths: input.MinExperienceMonths,
            MaxNoticePeriodDays: input.MaxNoticePeriodDays,
            VerifiedOnly: input.VerifiedOnly,
            LanguageCodes: input.LanguageCodes,
            SkillIds: input.SkillIds,
            CredentialTypeIds: input.CredentialTypeIds,
            First: first,
            After: after,
            Sort: sort
        );

        var result = await searchService.SearchAsync(request, ct);

        if (!result.IsSuccess || result.Page == null)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Candidate search failed.")
                .SetCode(result.ErrorCode ?? "SEARCH_FAILED")
                .Build());
        }

        var edges = result.Page.Items.Select(item => new CandidateSearchEdge
        {
            Cursor = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"candidate|{item.Id:N}")),
            Node = new MaskedCandidateCard
            {
                Id = item.CandidateProfileId,
                DisplayName = item.DisplayName ?? "Candidate",
                RoleName = item.RoleName,
                SpecialisationName = item.SpecialisationName,
                ExperienceMonths = item.ExperienceMonths,
                City = item.City,
                State = item.State,
                VerificationFlags = item.VerificationFlags ?? Array.Empty<string>(),
                IsSearchable = item.IsSearchable
            }
        }).ToList();

        var pageInfo = new PageInfoDto(
            HasNextPage: result.Page.PageInfo.HasNextPage,
            HasPreviousPage: result.Page.PageInfo.HasPreviousPage,
            StartCursor: result.Page.PageInfo.StartCursor,
            EndCursor: result.Page.PageInfo.EndCursor
        );

        return new CandidateSearchConnection
        {
            Edges = edges,
            PageInfo = pageInfo,
            TotalCount = result.Page.TotalCount
        };
    }

    public async Task<JobCandidateMatchesConnection> JobCandidateMatches(
        JobCandidateMatchesInput input,
        [Service] JobCandidateMatchesService jobCandidateMatchesService,
        CancellationToken ct = default)
    {
        // Validate input
        if (input.OrganisationId == Guid.Empty)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("OrganisationId must not be empty.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        if (input.JobPostingId == Guid.Empty)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("JobPostingId must not be empty.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        if (input.First <= 0)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("First must be greater than zero.")
                .SetCode(CandidateSearchErrorCodes.InvalidFilter)
                .Build());
        }

        // Resolve caller user id from context (since input doesn't have CallerUserAccountId)
        var callerId = ResolveCallerUserId(null);
        if (callerId == Guid.Empty)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("Unauthenticated or missing caller user account identifier.")
                .SetCode("FORBIDDEN")
                .Build());
        }

        // Build the request for the service
        var request = new JobCandidateMatchesRequest(
            OrganisationId: input.OrganisationId,
            UserAccountId: callerId,
            JobPostingId: input.JobPostingId,
            First: input.First,
            After: input.After,
            Sort: input.Sort);

        var result = await jobCandidateMatchesService.GetMatchesAsync(request, ct);

        if (!result.IsSuccess || result.Page == null)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Job candidate matches failed.")
                .SetCode(result.ErrorCode ?? "MATCHES_FAILED")
                .Build());
        }

        var edges = result.Page.Items.Select(item => new JobCandidateMatchesEdge
        {
            Cursor = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"candidate|{item.Candidate.CandidateProfileId:N}")),
            Node = new JobCandidateMatchesItemGql(
                new MaskedCandidateCard
                {
                    Id = item.Candidate.CandidateProfileId,
                    DisplayName = item.Candidate.DisplayName ?? "Candidate",
                    RoleName = item.Candidate.RoleName,
                    SpecialisationName = item.Candidate.SpecialisationName,
                    ExperienceMonths = item.Candidate.ExperienceMonths,
                    City = item.Candidate.City,
                    State = item.Candidate.State,
                    VerificationFlags = item.Candidate.VerificationFlags ?? Array.Empty<string>(),
                    IsSearchable = item.Candidate.IsSearchable
                },
                new CandidateMatchExplanationGql(
                    item.MatchExplanation.CandidateProfileId,
                    item.MatchExplanation.MatchScore,
                    item.MatchExplanation.ExperienceMet,
                    item.MatchExplanation.LocationMet,
                    item.MatchExplanation.MatchedSkills,
                    item.MatchExplanation.Summary)
            )
        }).ToList();

        var pageInfo = new PageInfoDto(
            HasNextPage: result.Page.PageInfo.HasNextPage,
            HasPreviousPage: result.Page.PageInfo.HasPreviousPage,
            StartCursor: result.Page.PageInfo.StartCursor,
            EndCursor: result.Page.PageInfo.EndCursor);

        return new JobCandidateMatchesConnection
        {
            Edges = edges,
            PageInfo = pageInfo,
            TotalCount = result.Page.TotalCount,
            JobTitle = result.Page.JobTitle
        };
    }

    private Guid ResolveCallerUserId(Guid? explicitUserId)
        => IndiaWorks.Api.Security.AuthenticatedCaller.Require(_httpContextAccessor, explicitUserId);

}
