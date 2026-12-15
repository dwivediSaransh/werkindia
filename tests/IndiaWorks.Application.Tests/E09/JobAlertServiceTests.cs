using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Domain.E09;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E09;

public sealed class JobAlertServiceTests
{
    private sealed class InMemoryJobAlertRepository : IJobAlertRepository
    {
        public readonly List<SavedJobSearch> SavedSearches = new();
        public readonly List<JobAlertSubscription> Subscriptions = new();
        public readonly List<JobAlertDelivery> Deliveries = new();

        public Task<SavedJobSearch?> GetSavedSearchByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(SavedSearches.FirstOrDefault(x => x.Id == id));

        public Task<SavedJobSearch?> GetSavedSearchByNameAsync(Guid candidateProfileId, string name, CancellationToken cancellationToken = default) =>
            Task.FromResult(SavedSearches.FirstOrDefault(x => x.CandidateProfileId == candidateProfileId && x.Name == name));

        public Task<IReadOnlyList<SavedJobSearch>> GetSavedSearchesByCandidateAsync(Guid candidateProfileId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SavedJobSearch>>(
                SavedSearches.Where(x => x.CandidateProfileId == candidateProfileId)
                    .OrderByDescending(x => x.UpdatedAt)
                    .ThenBy(x => x.Id)
                    .ToList());

        public Task AddSavedSearchAsync(SavedJobSearch search, CancellationToken cancellationToken = default)
        {
            SavedSearches.Add(search);
            return Task.CompletedTask;
        }

        public Task UpdateSavedSearchAsync(SavedJobSearch search, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task DeleteSavedSearchAsync(SavedJobSearch search, CancellationToken cancellationToken = default)
        {
            SavedSearches.Remove(search);
            return Task.CompletedTask;
        }

        public Task ClearDefaultSavedSearchesAsync(Guid candidateProfileId, Guid exceptId, CancellationToken cancellationToken = default)
        {
            foreach (var item in SavedSearches.Where(x => x.CandidateProfileId == candidateProfileId && x.Id != exceptId))
            {
                item.SetDefault(false);
            }
            return Task.CompletedTask;
        }

        public Task<JobAlertSubscription?> GetSubscriptionByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Subscriptions.FirstOrDefault(x => x.Id == id));

        public Task<IReadOnlyList<JobAlertSubscription>> GetSubscriptionsByCandidateAsync(Guid candidateProfileId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<JobAlertSubscription>>(
                Subscriptions.Where(x => x.CandidateProfileId == candidateProfileId)
                    .OrderByDescending(x => x.CreatedAt)
                    .ThenBy(x => x.Id)
                    .ToList());

        public Task AddSubscriptionAsync(JobAlertSubscription subscription, CancellationToken cancellationToken = default)
        {
            Subscriptions.Add(subscription);
            return Task.CompletedTask;
        }

        public Task UpdateSubscriptionAsync(JobAlertSubscription subscription, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task DeleteSubscriptionAsync(JobAlertSubscription subscription, CancellationToken cancellationToken = default)
        {
            Subscriptions.Remove(subscription);
            return Task.CompletedTask;
        }

        public Task<bool> DeliveryExistsAsync(Guid subscriptionId, Guid jobPostingId, string channel, string deliveryWindowKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(Deliveries.Any(x =>
                x.JobAlertSubscriptionId == subscriptionId &&
                x.JobPostingId == jobPostingId &&
                x.Channel == channel &&
                x.DeliveryWindowKey == deliveryWindowKey));

        public Task<(IReadOnlyList<JobAlertDelivery> Items, int TotalCount, string? NextCursor)> GetDeliveriesAsync(
            Guid candidateProfileId,
            Guid? subscriptionId,
            int first,
            string? after,
            CancellationToken cancellationToken = default)
        {
            var query = Deliveries.Where(x => x.CandidateProfileId == candidateProfileId);
            if (subscriptionId.HasValue && subscriptionId.Value != Guid.Empty)
                query = query.Where(x => x.JobAlertSubscriptionId == subscriptionId.Value);

            var total = query.Count();
            var items = query.OrderByDescending(x => x.QueuedAt).ThenBy(x => x.Id).Take(first).ToList();
            return Task.FromResult<(IReadOnlyList<JobAlertDelivery>, int, string?)>((items, total, null));
        }

        public Task AddDeliveryAsync(JobAlertDelivery delivery, CancellationToken cancellationToken = default)
        {
            Deliveries.Add(delivery);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<JobAlertSubscription>> GetActiveSubscriptionsAsync(Guid? subscriptionId = null, CancellationToken cancellationToken = default)
        {
            var query = Subscriptions.Where(x => x.IsActive);
            if (subscriptionId.HasValue && subscriptionId.Value != Guid.Empty)
            {
                query = query.Where(x => x.Id == subscriptionId.Value);
            }
            return Task.FromResult<IReadOnlyList<JobAlertSubscription>>(query.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).ToList());
        }

        public Task AddRunAsync(JobAlertRun run, CancellationToken cancellationToken = default)
        {
            // For simplicity, we are not storing runs in this test repository.
            // If needed, we could add a Runs list and add the run to it.
            return Task.CompletedTask;
        }

        public Task UpdateRunAsync(JobAlertRun run, CancellationToken cancellationToken = default)
        {
            // Similarly, we are not storing runs, so no update needed.
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task SaveJobSearch_CreatesAndUpdatesSearch()
    {
        var repo = new InMemoryJobAlertRepository();
        var service = new JobAlertService(repo, NullLogger<JobAlertService>.Instance);
        var candidateId = Guid.NewGuid();

        // 1. Create
        var req1 = new SaveJobSearchRequest(candidateId, "{\"keywords\":\"Electrician\"}", "Electrician Search", "RELEVANCE", true);
        var res1 = await service.SaveJobSearchAsync(req1);

        Assert.True(res1.Success);
        Assert.NotNull(res1.Item);
        Assert.True(res1.Item!.IsDefault);

        // 2. Query
        var list = await service.GetSavedSearchesAsync(candidateId);
        Assert.Single(list);

        // 3. Update
        var req2 = new SaveJobSearchRequest(candidateId, "{\"keywords\":\"Master Electrician\"}", "Electrician Search", "DATE_DESC", true, res1.Item.Id);
        var res2 = await service.SaveJobSearchAsync(req2);
        Assert.True(res2.Success);
        Assert.Equal("{\"keywords\":\"Master Electrician\"}", res2.Item!.FilterJson);
    }

    [Fact]
    public async Task CreateJobAlert_RequiresExplicitChannelOptIn()
    {
        var repo = new InMemoryJobAlertRepository();
        var service = new JobAlertService(repo, NullLogger<JobAlertService>.Instance);
        var candidateId = Guid.NewGuid();

        // Without opt-in -> rejects with CHANNEL_NOT_OPTED_IN
        var reqWithoutOptIn = new CreateJobAlertRequest(
            candidateId,
            AlertChannel.WhatsApp,
            AlertFrequency.Daily,
            ExplicitChannelOptIn: false,
            FilterJson: "{\"keywords\":\"Driver\"}");

        var resFail = await service.CreateJobAlertAsync(reqWithoutOptIn);
        Assert.False(resFail.Success);
        Assert.Equal(AlertErrorCodes.ChannelNotOptedIn, resFail.ErrorCode);

        // With explicit opt-in -> succeeds
        var reqWithOptIn = new CreateJobAlertRequest(
            candidateId,
            AlertChannel.WhatsApp,
            AlertFrequency.Daily,
            ExplicitChannelOptIn: true,
            FilterJson: "{\"keywords\":\"Driver\"}");

        var resSuccess = await service.CreateJobAlertAsync(reqWithOptIn);
        Assert.True(resSuccess.Success);
        Assert.NotNull(resSuccess.Item);
        Assert.Equal(AlertChannel.WhatsApp, resSuccess.Item!.Channel);
    }

    [Fact]
    public async Task JobAlert_Lifecycle_Pause_Resume_Delete()
    {
        var repo = new InMemoryJobAlertRepository();
        var service = new JobAlertService(repo, NullLogger<JobAlertService>.Instance);
        var candidateId = Guid.NewGuid();

        var createReq = new CreateJobAlertRequest(
            candidateId,
            AlertChannel.Sms,
            AlertFrequency.Instant,
            ExplicitChannelOptIn: true,
            FilterJson: "{\"keywords\":\"Plumber\"}");

        var createRes = await service.CreateJobAlertAsync(createReq);
        Assert.True(createRes.Success);
        var alertId = createRes.Item!.Id;
        Assert.True(createRes.Item.IsActive);

        // Pause
        var pauseRes = await service.PauseJobAlertAsync(alertId, candidateId);
        Assert.True(pauseRes.Success);
        Assert.False(pauseRes.Item!.IsActive);

        // Resume
        var resumeRes = await service.ResumeJobAlertAsync(alertId, candidateId);
        Assert.True(resumeRes.Success);
        Assert.True(resumeRes.Item!.IsActive);

        // Delete
        var deleteSuccess = await service.DeleteJobAlertAsync(alertId, candidateId);
        Assert.True(deleteSuccess);

        var remaining = await service.GetMyJobAlertsAsync(candidateId);
        Assert.Empty(remaining);
    }
}
