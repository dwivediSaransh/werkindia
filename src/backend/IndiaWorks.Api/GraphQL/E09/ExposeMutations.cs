using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Api.GraphQL.E09.Types;

namespace IndiaWorks.Api.GraphQL.E09;

[ExtendObjectType(OperationTypeNames.Mutation)]
public sealed class SavedJobMutations
{
    [GraphQLDescription("Idempotently saves (bookmarks) a job posting for a candidate.")]
    public async Task<SaveJobPayload> SaveJob(
        SaveJobInput input,
        [Service] SavedJobService savedJobService,
        CancellationToken cancellationToken)
    {
        var request = new SaveJobRequest(input.CandidateProfileId, input.JobPostingId);
        var result = await savedJobService.SaveJobAsync(request, cancellationToken);

        return new SaveJobPayload
        {
            Success = result.Success,
            AlreadySaved = result.AlreadySaved,
            ErrorCode = result.ErrorCode,
            ErrorMessage = result.ErrorMessage
        };
    }

    [GraphQLDescription("Idempotently unsaves a job posting for a candidate.")]
    public async Task<UnsaveJobPayload> UnsaveJob(
        UnsaveJobInput input,
        [Service] SavedJobService savedJobService,
        CancellationToken cancellationToken)
    {
        var request = new UnsaveJobRequest(input.CandidateProfileId, input.JobPostingId);
        var result = await savedJobService.UnsaveJobAsync(request, cancellationToken);

        return new UnsaveJobPayload
        {
            Success = result.Success,
            WasSaved = result.WasSaved,
            ErrorCode = result.ErrorCode,
            ErrorMessage = result.ErrorMessage
        };
    }

    [GraphQLDescription("Creates an attributed share link for WhatsApp, Facebook, Telegram or native mobile sharing.")]
    public async Task<CreateJobShareLinkPayload> CreateJobShareLink(
        CreateJobShareLinkInput input,
        [Service] JobLinkService jobLinkService,
        CancellationToken cancellationToken)
    {
        var request = new CreateJobShareLinkRequest(input.JobPostingId, input.Channel, input.CandidateProfileId);
        var result = await jobLinkService.CreateShareLinkAsync(request, cancellationToken);

        return new CreateJobShareLinkPayload
        {
            Success = result.Success,
            ShareLinkId = result.ShareLinkId,
            ShareUrl = result.ShareUrl,
            ErrorCode = result.ErrorCode,
            ErrorMessage = result.ErrorMessage
        };
    }
}
