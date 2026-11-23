using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Api.GraphQL.E08.Types;
using IndiaWorks.Application.Features.E08.Implement;

namespace IndiaWorks.Api.GraphQL.E08;

[ExtendObjectType(OperationTypeNames.Mutation)]
public sealed class CandidateApplicationMutations(IHttpContextAccessor accessor)
{
    public async Task<ApplyToJobPayload> SubmitMyJobApplication(Guid jobPostingId, string displayName,
        [Service] CandidateApplicationSubmissionService workflow, CancellationToken ct)
    {
        var caller = RequireCandidate();
        var result = await workflow.SubmitAsync(caller, jobPostingId, displayName, ct);
        return Payload(result);
    }
    private Guid RequireCandidate()
    {
        var caller = IndiaWorks.Api.Security.AuthenticatedCaller.Require(accessor);
        if (!string.Equals(accessor.HttpContext?.User.FindFirst("persona")?.Value, "Candidate", StringComparison.OrdinalIgnoreCase))
            throw new GraphQLException(ErrorBuilder.New().SetCode("FORBIDDEN").SetMessage("Candidate sign-in is required.").Build());
        return caller;
    }
    private static ApplyToJobPayload Payload(ApplyToJobResult result) => new()
    {
        Success=result.IsSuccess, ApplicationId=result.ApplicationId, Status=result.Status?.ToString(),
        IsDuplicate=result.IsDuplicate, ErrorCode=result.ErrorCode, ErrorMessage=result.ErrorMessage
    };

    [GraphQLDescription("Submits an idempotent job application with snapshot and screening answers.")]
    public async Task<ApplyToJobPayload> ApplyToJob(
        ApplyToJobInput input,
        [Service] IApplyToJobService service,
        [Service] ICandidateApplicationIdentityStore identity,
        CancellationToken cancellationToken)
    {
        var caller = RequireCandidate();
        if (!await identity.OwnsAsync(caller, input.CandidateProfileId, cancellationToken) || await identity.IsBlockedAsync(input.CandidateProfileId, input.JobPostingId, cancellationToken))
            throw new GraphQLException(ErrorBuilder.New().SetCode("FORBIDDEN").SetMessage("This application is not available to the current candidate.").Build());
        var screeningSubmissions = input.ScreeningAnswers?.Select(a =>
            new ScreeningAnswerSubmission(a.RequirementKey, a.AnswerJson, a.EvaluationStatus)).ToList();

        var request = new ApplyToJobRequest(
            input.CandidateProfileId,
            input.JobPostingId,
            input.Source,
            screeningSubmissions,
            input.CandidateSnapshotJson,
            input.JobSnapshotJson);

        var result = await identity.WithLockAsync(caller, input.JobPostingId, () => service.ApplyAsync(request with { CandidateSnapshotJson=null, JobSnapshotJson=null }, cancellationToken), cancellationToken);

        return new ApplyToJobPayload
        {
            Success = result.IsSuccess,
            ApplicationId = result.ApplicationId,
            Status = result.Status?.ToString(),
            IsDuplicate = result.IsDuplicate,
            ErrorCode = result.ErrorCode,
            ErrorMessage = result.ErrorMessage
        };
    }
}
