using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Api.GraphQL.E09.Types;
using IndiaWorks.Api.Security;

namespace IndiaWorks.Api.GraphQL.E09;

[ExtendObjectType(OperationTypeNames.Query)]
public sealed class SavedJobQueries(IHttpContextAccessor accessor)
{
    [GraphQLDescription("Returns saved jobs scoped to the specified candidate profile.")]
    public async Task<SavedJobsConnection> MySavedJobs(
        Guid candidateProfileId,
        int? first,
        string? after,
        [Service] SavedJobService savedJobService,
        CancellationToken cancellationToken)
    {
        var result = await savedJobService.GetMySavedJobsAsync(
            AuthenticatedCaller.RequireCandidate(accessor),
            candidateProfileId,
            first ?? 20,
            after,
            cancellationToken);

        if (!result.Success)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetCode(result.ErrorCode ?? "SAVED_JOBS_ERROR")
                .SetMessage(result.ErrorMessage ?? "Failed to query saved jobs.")
                .Build());
        }

        return new SavedJobsConnection
        {
            Items = result.Items.Select(x => new SavedJobItemType
            {
                CandidateProfileId = x.CandidateProfileId,
                JobPostingId = x.JobPostingId,
                SavedAt = x.SavedAt
            }).ToList(),
            TotalCount = result.TotalCount,
            NextCursor = result.NextCursor
        };
    }

    [GraphQLDescription("Resolves a public job posting by short public code for canonical web and mobile sharing.")]
    public async Task<PublicJobPayload> PublicJob(
        string publicCode,
        [Service] JobLinkService jobLinkService,
        CancellationToken cancellationToken)
    {
        var result = await jobLinkService.ResolvePublicJobAsync(publicCode, cancellationToken);

        return new PublicJobPayload
        {
            Success = result.Success,
            JobPostingId = result.JobPostingId,
            Title = result.Title,
            Slug = result.Slug,
            Status = result.Status,
            IsActive = result.IsActive,
            CanonicalUrl = result.CanonicalUrl,
            ErrorCode = result.ErrorCode,
            ErrorMessage = result.ErrorMessage
        };
    }

    [GraphQLDescription("Returns candidate's saved job searches ordered deterministically.")]
    public async Task<IReadOnlyList<SavedJobSearchType>> SavedJobSearches(
        Guid candidateProfileId,
        [Service] JobAlertService jobAlertService,
        CancellationToken cancellationToken)
    {
        var items = await jobAlertService.GetSavedSearchesAsync(candidateProfileId, cancellationToken);
        return items.Select(x => new SavedJobSearchType
        {
            Id = x.Id,
            CandidateProfileId = x.CandidateProfileId,
            Name = x.Name,
            FilterJson = x.FilterJson,
            SortCode = x.SortCode,
            IsDefault = x.IsDefault,
            FilterSchemaVersion = x.FilterSchemaVersion,
            CreatedAt = x.CreatedAt,
            UpdatedAt = x.UpdatedAt
        }).ToList();
    }

    [GraphQLDescription("Returns candidate's active and paused job alert subscriptions.")]
    public async Task<IReadOnlyList<JobAlertType>> MyJobAlerts(
        Guid candidateProfileId,
        [Service] JobAlertService jobAlertService,
        CancellationToken cancellationToken)
    {
        var items = await jobAlertService.GetMyJobAlertsAsync(candidateProfileId, cancellationToken);
        return items.Select(sub => new JobAlertType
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
        }).ToList();
    }

    [GraphQLDescription("Returns job alert delivery history with cursor pagination.")]
    public async Task<JobAlertDeliveriesConnection> JobAlertDeliveries(
        Guid candidateProfileId,
        Guid? subscriptionId,
        int? first,
        string? after,
        [Service] JobAlertService jobAlertService,
        CancellationToken cancellationToken)
    {
        var result = await jobAlertService.GetDeliveriesAsync(
            candidateProfileId,
            subscriptionId,
            first ?? 20,
            after,
            cancellationToken);

        if (!result.Success)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetCode(result.ErrorCode ?? "ALERT_DELIVERIES_ERROR")
                .SetMessage(result.ErrorMessage ?? "Failed to retrieve alert deliveries.")
                .Build());
        }

        return new JobAlertDeliveriesConnection
        {
            Items = result.Items.Select(x => new JobAlertDeliveryItemType
            {
                Id = x.Id,
                JobAlertRunId = x.JobAlertRunId,
                JobAlertSubscriptionId = x.JobAlertSubscriptionId,
                CandidateProfileId = x.CandidateProfileId,
                JobPostingId = x.JobPostingId,
                Channel = x.Channel,
                DeliveryWindowKey = x.DeliveryWindowKey,
                ProviderMessageId = x.ProviderMessageId,
                Status = x.Status,
                QueuedAt = x.QueuedAt,
                SentAt = x.SentAt,
                DeliveredAt = x.DeliveredAt,
                ErrorMessage = x.ErrorMessage
            }).ToList(),
            TotalCount = result.TotalCount,
            NextCursor = result.NextCursor
        };
    }
}
