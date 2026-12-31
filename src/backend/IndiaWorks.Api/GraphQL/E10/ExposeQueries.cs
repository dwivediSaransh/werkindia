using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Api.GraphQL.E04.Types;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Domain.E04;
using IndiaWorks.Api.GraphQL.E10.Types;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E04.Provision;
using IndiaWorks.Application.Features.E10.Implement;

namespace IndiaWorks.Api.GraphQL.E10;

[ExtendObjectType(OperationTypeNames.Query)]
public sealed class JobApplicantQueries
{
    public async Task<JobApplicantConnectionV7> JobApplicantsV7(
        Guid jobPostingId,
        Guid? organisationId = null,
        int first = 20,
        string? after = null,
        string? status = null,
        string? stage = null,
        [Service] IJobApplicantsQueryService applicantsService = default!,
        [Service] IOrganisationCommercialAccessStateRepository accessStateRepository = default!,
        [Service] IHttpContextAccessor context = default!,
        [Service] IOrganisationMembershipRepository memberships = default!,
        [Service] ApplicantUnlockService applicantAccess = default!,
        CancellationToken ct = default)
    {
        var jobOrganisationId = await ApplicantUnlockOperation.RunAsync(context, async actor =>
        {
            if (!organisationId.HasValue)
                return await applicantAccess.RequireRecruitingOrganisationAsync(actor, jobPostingId, ct);

            var membership = await memberships.GetAsync(organisationId.Value, actor, ct);
            if (membership?.CanManageJobs() != true)
                throw new ApplicantAccessException("FORBIDDEN", "Recruiting access to the organisation is required.");

            return organisationId.Value;
        });

        var request = new JobApplicantsQueryRequest(
            OrganisationId: jobOrganisationId,
            JobPostingId: jobPostingId,
            First: first,
            After: after,
            Status: status,
            Stage: stage
        );

        var queryResult = await applicantsService.QueryApplicantsAsync(request, ct);

        if (!queryResult.IsSuccess)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(queryResult.ErrorMessage ?? "Failed to query applicants.")
                .SetCode(queryResult.ErrorCode ?? "QUERY_FAILED")
                .Build());
        }

        // Fetch commercial access state for organisation
        var accessState = await accessStateRepository.GetByOrganisationIdAsync(jobOrganisationId, ct);
        var freeLimit = accessState?.FreeCandidateUnlockLimit ?? OrganisationCommercialAccessState.LifetimeFreeUnlockLimit;
        var freeUsed = accessState?.FreeCandidateUnlockUsed ?? 0;
        var freeRemaining = Math.Max(0, freeLimit - freeUsed);
        var paywallActive = freeRemaining <= 0;

        var accessStatusResult = new CandidateAccessStatusResult
        {
            FreeLimit = freeLimit,
            FreeUsed = freeUsed,
            FreeRemaining = freeRemaining,
            PaywallActive = paywallActive,
            PaidAccessActive = false
        };

        int skip = 0;
        if (!string.IsNullOrWhiteSpace(after))
        {
            if (!int.TryParse(after, out skip))
            {
                try
                {
                    var decoded = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(after));
                    int.TryParse(decoded, out skip);
                }
                catch
                {
                    skip = 0;
                }
            }
        }

        var edges = queryResult.Items.Select((item, idx) =>
        {
            var cursorVal = (skip + idx + 1).ToString();
            var cursor = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(cursorVal));
            return new JobApplicantEdgeV7(
                Cursor: cursor,
                ApplicationId: item.ApplicationId,
                AppliedAt: item.AppliedAt,
                Status: item.Status,
                Candidate: new MaskedCandidateCardType(
                    Id: item.Candidate.CandidateProfileId,
                    DisplayName: item.Candidate.DisplayName,
                    AlreadyUnlocked: item.Candidate.AlreadyUnlocked,
                    ContactPhone: item.Candidate.ContactPhone,
                    ContactEmail: item.Candidate.ContactEmail,
                    RelationshipStage: item.Candidate.RelationshipStage,
                    NotesCount: item.Candidate.NotesCount,
                    Tags: item.Candidate.Tags
                ),
                RequirementAnswers: item.RequirementAnswers.Select(a => new ScreeningAnswerSummaryType(
                    RequirementKey: a.RequirementKey,
                    AnswerJson: a.AnswerJson,
                    EvaluationStatus: a.EvaluationStatus
                )).ToList()
            );
        }).ToList();

        var pageInfo = new PageInfoDto(
            HasNextPage: queryResult.HasNextPage,
            HasPreviousPage: skip > 0,
            StartCursor: edges.FirstOrDefault()?.Cursor,
            EndCursor: edges.LastOrDefault()?.Cursor
        );

        return new JobApplicantConnectionV7(
            Edges: edges,
            PageInfo: pageInfo,
            TotalCount: queryResult.TotalCount,
            AccessStatus: accessStatusResult,
            OrganisationId: jobOrganisationId
        );
    }
}
