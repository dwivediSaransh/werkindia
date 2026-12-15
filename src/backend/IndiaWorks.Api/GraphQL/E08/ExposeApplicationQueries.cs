using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Api.GraphQL.E08.Types;
using IndiaWorks.Application.Features.E08.Implement;

namespace IndiaWorks.Api.GraphQL.E08;

[ExtendObjectType(OperationTypeNames.Query)]
public sealed class CandidateApplicationQueries(IHttpContextAccessor accessor)
{
    [GraphQLDescription("Evaluates readiness and requirements before submitting a job application.")]
    public async Task<JobApplicationReadinessPayload> PrepareJobApplication(
        PrepareJobApplicationInput input,
        [Service] IJobApplicationReadinessService service,
        [Service] ICandidateApplicationIdentityStore identity,
        CancellationToken cancellationToken)
    {
        await RequireOwner(identity, input.CandidateProfileId, cancellationToken);
        if (await identity.IsBlockedAsync(input.CandidateProfileId, input.JobPostingId, cancellationToken))
            throw new GraphQLException(ErrorBuilder.New().SetCode("FORBIDDEN").SetMessage("This organisation is blocked.").Build());
        var screeningSubmissions = input.ScreeningAnswers?.Select(a =>
            new ScreeningAnswerSubmission(a.RequirementKey, a.AnswerJson, a.EvaluationStatus)).ToList();

        var request = new PrepareJobApplicationRequest(input.CandidateProfileId, input.JobPostingId, screeningSubmissions);
        var result = await service.PrepareAsync(request, cancellationToken);

        return new JobApplicationReadinessPayload
        {
            Success = result.IsSuccess,
            IsReady = result.IsReady,
            HasAlreadyApplied = result.HasAlreadyApplied,
            ErrorCode = result.ErrorCode,
            ErrorMessage = result.ErrorMessage,
            HardBlocks = result.HardBlocks,
            Warnings = result.Warnings,
            MissingFields = result.MissingFields,
            RequiredJustInTimeFields = result.RequiredJustInTimeFields,
            JobTitle = result.JobTitle,
            OrganisationId = result.OrganisationId
        };
    }

    [GraphQLDescription("Retrieves candidate's own job applications with status and timestamps.")]
    public async Task<CandidateApplicationsListPayload> MyApplications(
        Guid? candidateProfileId = null,
        int skip = 0,
        int take = 20,
        [Service] ICandidateApplicationRepository repository = default!,
        [Service] ICandidateApplicationIdentityStore identity = default!,
        [Service] IndiaWorks.Application.Features.E06.Implement.ICandidateProfileQueryRepository profiles = default!,
        CancellationToken cancellationToken = default)
    {
        if (take is <= 0 or > 100) take = 20;
        if (skip < 0) skip = 0;

        var caller = IndiaWorks.Api.Security.AuthenticatedCaller.Require(accessor);
        var profile = await profiles.GetByUserAccountIdAsync(caller, cancellationToken);
        if (profile is null)
            return new CandidateApplicationsListPayload { Items = [], TotalCount = 0, Skip = skip, Take = take };
        if (candidateProfileId.HasValue && candidateProfileId.Value != profile.ProfileId)
            throw new GraphQLException(ErrorBuilder.New().SetCode("FORBIDDEN").SetMessage("Candidate profile ownership is required.").Build());
        var ownProfileId = profile.ProfileId;
        await RequireOwner(identity, ownProfileId, cancellationToken);
        skip = Math.Max(0, skip); take = Math.Clamp(take, 1, 100);
        var total = await repository.CountByCandidateProfileIdAsync(ownProfileId, cancellationToken);
        var applications = await repository.GetByCandidateProfileIdAsync(ownProfileId, skip, take, cancellationToken);

        var items = applications.Select(a => new CandidateApplicationSummary
        {
            Id = a.Id,
            JobPostingId = a.JobPostingId,
            JobTitle = a.JobPosting?.Title ?? "Job Posting",
            Status = a.Status.ToString(),
            AppliedAt = a.AppliedAt,
            LastStatusAt = a.LastStatusAt,
            Source = a.Source.ToString()
        }).ToList();

        return new CandidateApplicationsListPayload
        {
            Items = items,
            TotalCount = total,
            Skip = skip,
            Take = take
        };
    }

    [GraphQLDescription("Retrieves the full lifecycle audit timeline and requirement answers for a job application.")]
    public async Task<ApplicationDetailTimelinePayload> ApplicationTimeline(
        Guid applicationId,
        [Service] ICandidateApplicationRepository repository,
        [Service] ICandidateApplicationIdentityStore identity,
        CancellationToken cancellationToken)
    {
        var app = await repository.GetByIdAsync(applicationId, cancellationToken);
        if (app == null)
        {
            return new ApplicationDetailTimelinePayload { Found = false };
        }

        await RequireOwner(identity, app.CandidateProfileId, cancellationToken);
        var timeline = app.Events.OrderBy(e => e.OccurredAt).Select(e => new ApplicationTimelineEventDto
        {
            Id = e.Id,
            EventType = e.EventType.ToString(),
            ActorType = e.ActorType.ToString(),
            ActorUserAccountId = e.ActorUserAccountId,
            OccurredAt = e.OccurredAt,
            DetailsJson = e.DetailsJson
        }).ToList();

        var answers = app.RequirementAnswers.Select(a => new ApplicationRequirementAnswerDto
        {
            Id = a.Id,
            RequirementType = a.RequirementType.ToString(),
            RequirementKey = a.RequirementKey,
            AnswerJson = a.AnswerJson,
            EvaluationStatus = a.EvaluationStatus.ToString()
        }).ToList();

        return new ApplicationDetailTimelinePayload
        {
            Found = true,
            ApplicationId = app.Id,
            CandidateProfileId = app.CandidateProfileId,
            JobPostingId = app.JobPostingId,
            JobTitle = app.JobPosting?.Title,
            Status = app.Status.ToString(),
            AppliedAt = app.AppliedAt,
            LastStatusAt = app.LastStatusAt,
            Timeline = timeline,
            RequirementAnswers = answers
        };
    }
    private async Task RequireOwner(ICandidateApplicationIdentityStore identity, Guid candidateId, CancellationToken ct)
    {
        var caller = IndiaWorks.Api.Security.AuthenticatedCaller.Require(accessor);
        if (!await identity.OwnsAsync(caller, candidateId, ct))
            throw new GraphQLException(ErrorBuilder.New().SetCode("FORBIDDEN").SetMessage("Candidate profile ownership is required.").Build());
    }
}
