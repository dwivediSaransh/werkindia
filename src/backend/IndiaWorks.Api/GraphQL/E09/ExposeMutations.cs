using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Application.Features.E08.Implement;
using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Api.GraphQL.E09.Types;
using IndiaWorks.Api.Security;

namespace IndiaWorks.Api.GraphQL.E09;

[ExtendObjectType(OperationTypeNames.Mutation)]
public sealed class SavedJobMutations(IHttpContextAccessor accessor)
{
    [GraphQLDescription("Idempotently saves (bookmarks) a job posting for a candidate.")]
    public async Task<SaveJobPayload> SaveJob(
        SaveJobInput input,
        [Service] SavedJobService savedJobService,
        CancellationToken cancellationToken)
    {
        var request = new SaveJobRequest(input.CandidateProfileId, input.JobPostingId);
        var result = await savedJobService.SaveJobAsync(AuthenticatedCaller.RequireCandidate(accessor), request, cancellationToken);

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
        var result = await savedJobService.UnsaveJobAsync(AuthenticatedCaller.RequireCandidate(accessor), request, cancellationToken);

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
        [Service] ICandidateApplicationIdentityStore candidateIdentity,
        CancellationToken cancellationToken)
    {
        if (input.CandidateProfileId is { } candidateId &&
            (!await candidateIdentity.OwnsAsync(AuthenticatedCaller.RequireCandidate(accessor), candidateId, cancellationToken) ||
                await candidateIdentity.IsBlockedAsync(candidateId, input.JobPostingId, cancellationToken)))
            return new CreateJobShareLinkPayload
            {
                ErrorCode = "FORBIDDEN",
                ErrorMessage = "Only the signed-in candidate can be attributed to this share."
            };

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

    [GraphQLDescription("Saves or updates a candidate's saved job search criteria.")]
    public async Task<SaveJobSearchPayload> SaveJobSearch(
        SaveJobSearchInput input,
        [Service] JobAlertService jobAlertService,
        CancellationToken cancellationToken)
    {
        var request = new SaveJobSearchRequest(
            input.CandidateProfileId,
            input.FilterJson,
            input.Name,
            input.SortCode,
            input.MakeDefault,
            input.Id);

        var result = await jobAlertService.SaveJobSearchAsync(request, cancellationToken);
        if (!result.Success || result.Item is null)
        {
            return new SaveJobSearchPayload
            {
                Success = false,
                ErrorCode = result.ErrorCode,
                ErrorMessage = result.ErrorMessage
            };
        }

        return new SaveJobSearchPayload
        {
            Success = true,
            SavedSearch = new SavedJobSearchType
            {
                Id = result.Item.Id,
                CandidateProfileId = result.Item.CandidateProfileId,
                Name = result.Item.Name,
                FilterJson = result.Item.FilterJson,
                SortCode = result.Item.SortCode,
                IsDefault = result.Item.IsDefault,
                FilterSchemaVersion = result.Item.FilterSchemaVersion,
                CreatedAt = result.Item.CreatedAt,
                UpdatedAt = result.Item.UpdatedAt
            }
        };
    }

    [GraphQLDescription("Deletes a candidate's saved job search.")]
    public async Task<bool> DeleteSavedJobSearch(
        Guid id,
        Guid candidateProfileId,
        [Service] JobAlertService jobAlertService,
        CancellationToken cancellationToken)
    {
        return await jobAlertService.DeleteSavedJobSearchAsync(id, candidateProfileId, cancellationToken);
    }

    [GraphQLDescription("Creates a new job alert subscription requiring explicit channel opt-in.")]
    public async Task<JobAlertPayload> CreateJobAlertV2(
        CreateJobAlertV2Input input,
        [Service] JobAlertService jobAlertService,
        CancellationToken cancellationToken)
    {
        var request = new CreateJobAlertRequest(
            input.CandidateProfileId,
            input.Channel,
            input.Frequency,
            input.ExplicitChannelOptIn,
            input.SavedSearchId,
            input.Name,
            input.FilterJson,
            input.Timezone,
            input.QuietHoursStart,
            input.QuietHoursEnd);

        var result = await jobAlertService.CreateJobAlertAsync(request, cancellationToken);
        if (!result.Success || result.Item is null)
        {
            return new JobAlertPayload
            {
                Success = false,
                ErrorCode = result.ErrorCode,
                ErrorMessage = result.ErrorMessage
            };
        }

        return new JobAlertPayload
        {
            Success = true,
            Alert = MapAlert(result.Item)
        };
    }

    [GraphQLDescription("Pauses an active job alert subscription.")]
    public async Task<JobAlertPayload> PauseJobAlert(
        Guid id,
        Guid candidateProfileId,
        [Service] JobAlertService jobAlertService,
        CancellationToken cancellationToken)
    {
        var result = await jobAlertService.PauseJobAlertAsync(id, candidateProfileId, cancellationToken);
        return new JobAlertPayload
        {
            Success = result.Success,
            Alert = result.Item is not null ? MapAlert(result.Item) : null,
            ErrorCode = result.ErrorCode,
            ErrorMessage = result.ErrorMessage
        };
    }

    [GraphQLDescription("Resumes a paused job alert subscription.")]
    public async Task<JobAlertPayload> ResumeJobAlert(
        Guid id,
        Guid candidateProfileId,
        [Service] JobAlertService jobAlertService,
        CancellationToken cancellationToken)
    {
        var result = await jobAlertService.ResumeJobAlertAsync(id, candidateProfileId, cancellationToken);
        return new JobAlertPayload
        {
            Success = result.Success,
            Alert = result.Item is not null ? MapAlert(result.Item) : null,
            ErrorCode = result.ErrorCode,
            ErrorMessage = result.ErrorMessage
        };
    }

    [GraphQLDescription("Deletes a job alert subscription.")]
    public async Task<bool> DeleteJobAlert(
        Guid id,
        Guid candidateProfileId,
        [Service] JobAlertService jobAlertService,
        CancellationToken cancellationToken)
    {
        return await jobAlertService.DeleteJobAlertAsync(id, candidateProfileId, cancellationToken);
    }

    private static JobAlertType MapAlert(IndiaWorks.Domain.E09.JobAlertSubscription sub) => new()
    {
        Id = sub.Id,
        CandidateProfileId = sub.CandidateProfileId,
        SavedJobSearchId = sub.SavedJobSearchId,
        Name = sub.Name,
        FilterJson = sub.FilterJson,
        Channel = sub.Channel,
        Frequency = sub.Frequency,
        Active = sub.IsActive,
        Timezone = sub.Timezone,
        QuietHoursStart = sub.QuietHoursStart,
        QuietHoursEnd = sub.QuietHoursEnd,
        LastEvaluatedAt = sub.Watermark,
        LastDeliveredAt = sub.LastDeliveredAt,
        ConsecutiveFailureCount = sub.ConsecutiveFailureCount,
        CreatedAt = sub.CreatedAt,
        UpdatedAt = sub.UpdatedAt
    };
}
