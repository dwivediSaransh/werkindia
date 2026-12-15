using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E09;

namespace IndiaWorks.Application.Features.E09.Implement;

public interface IJobAlertRepository
{
    // Saved searches
    Task<SavedJobSearch?> GetSavedSearchByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<SavedJobSearch?> GetSavedSearchByNameAsync(Guid candidateProfileId, string name, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SavedJobSearch>> GetSavedSearchesByCandidateAsync(Guid candidateProfileId, CancellationToken cancellationToken = default);
    Task AddSavedSearchAsync(SavedJobSearch search, CancellationToken cancellationToken = default);
    Task UpdateSavedSearchAsync(SavedJobSearch search, CancellationToken cancellationToken = default);
    Task DeleteSavedSearchAsync(SavedJobSearch search, CancellationToken cancellationToken = default);
    Task ClearDefaultSavedSearchesAsync(Guid candidateProfileId, Guid exceptId, CancellationToken cancellationToken = default);

    // Alert subscriptions
    Task<JobAlertSubscription?> GetSubscriptionByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JobAlertSubscription>> GetSubscriptionsByCandidateAsync(Guid candidateProfileId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<JobAlertSubscription>> GetActiveSubscriptionsAsync(Guid? subscriptionId = null, CancellationToken cancellationToken = default);
    Task AddSubscriptionAsync(JobAlertSubscription subscription, CancellationToken cancellationToken = default);
    Task UpdateSubscriptionAsync(JobAlertSubscription subscription, CancellationToken cancellationToken = default);
    Task DeleteSubscriptionAsync(JobAlertSubscription subscription, CancellationToken cancellationToken = default);

    // Runs
    Task AddRunAsync(JobAlertRun run, CancellationToken cancellationToken = default);
    Task UpdateRunAsync(JobAlertRun run, CancellationToken cancellationToken = default);

    // Deliveries
    Task<bool> DeliveryExistsAsync(Guid subscriptionId, Guid jobPostingId, string channel, string deliveryWindowKey, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<JobAlertDelivery> Items, int TotalCount, string? NextCursor)> GetDeliveriesAsync(
        Guid candidateProfileId,
        Guid? subscriptionId,
        int first,
        string? after,
        CancellationToken cancellationToken = default);
    Task AddDeliveryAsync(JobAlertDelivery delivery, CancellationToken cancellationToken = default);
}
