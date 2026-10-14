using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Api.GraphQL.E08.Types;
using IndiaWorks.Application.Features.E08.Implement;

namespace IndiaWorks.Api.GraphQL.E08;

[ExtendObjectType(OperationTypeNames.Mutation)]
public sealed class CandidateApplicationMutations
{
    [GraphQLDescription("Submits an idempotent job application with snapshot and screening answers.")]
    public async Task<ApplyToJobPayload> ApplyToJob(
        ApplyToJobInput input,
        [Service] IApplyToJobService service,
        CancellationToken cancellationToken)
    {
        var screeningSubmissions = input.ScreeningAnswers?.Select(a =>
            new ScreeningAnswerSubmission(a.RequirementKey, a.AnswerJson, a.EvaluationStatus)).ToList();

        var request = new ApplyToJobRequest(
            input.CandidateProfileId,
            input.JobPostingId,
            input.Source,
            screeningSubmissions,
            input.CandidateSnapshotJson,
            input.JobSnapshotJson);

        var result = await service.ApplyAsync(request, cancellationToken);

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
