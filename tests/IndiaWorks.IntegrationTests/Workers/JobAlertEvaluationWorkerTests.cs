using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E09;
using IndiaWorks.Workers.Workers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.IntegrationTests.Workers;

public class JobAlertEvaluationWorkerTests
{
    private sealed class InMemoryJobAlertRepository : IJobAlertRepository
    {
        public readonly List<SavedJobSearch> SavedSearches = new();
        public readonly List<JobAlertSubscription> Subscriptions = new();
        public readonly List<JobAlertRun> Runs = new();
        public readonly List<JobAlertDelivery> Deliveries = new();

        public Task<SavedJobSearch?> GetSavedSearchByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(SavedSearches.FirstOrDefault(x => x.Id == id));

        public Task<SavedJobSearch?> GetSavedSearchByNameAsync(Guid candidateProfileId, string name, CancellationToken cancellationToken = default) =>
            Task.FromResult(SavedSearches.FirstOrDefault(x => x.CandidateProfileId == candidateProfileId && x.Name == name));

        public Task<IReadOnlyList<SavedJobSearch>> GetSavedSearchesByCandidateAsync(Guid candidateProfileId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<SavedJobSearch>>(SavedSearches.Where(x => x.CandidateProfileId == candidateProfileId).ToList());

        public Task AddSavedSearchAsync(SavedJobSearch search, CancellationToken cancellationToken = default)
        {
            SavedSearches.Add(search);
            return Task.CompletedTask;
        }

        public Task UpdateSavedSearchAsync(SavedJobSearch search, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task DeleteSavedSearchAsync(SavedJobSearch search, CancellationToken cancellationToken = default)
        {
            SavedSearches.Remove(search);
            return Task.CompletedTask;
        }

        public Task ClearDefaultSavedSearchesAsync(Guid candidateProfileId, Guid exceptId, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<JobAlertSubscription?> GetSubscriptionByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Subscriptions.FirstOrDefault(x => x.Id == id));

        public Task<IReadOnlyList<JobAlertSubscription>> GetSubscriptionsByCandidateAsync(Guid candidateProfileId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<JobAlertSubscription>>(Subscriptions.Where(x => x.CandidateProfileId == candidateProfileId).ToList());

        public Task<IReadOnlyList<JobAlertSubscription>> GetActiveSubscriptionsAsync(Guid? subscriptionId = null, CancellationToken cancellationToken = default)
        {
            var query = Subscriptions.Where(x => x.IsActive);
            if (subscriptionId.HasValue && subscriptionId.Value != Guid.Empty)
                query = query.Where(x => x.Id == subscriptionId.Value);

            return Task.FromResult<IReadOnlyList<JobAlertSubscription>>(query.ToList());
        }

        public Task AddSubscriptionAsync(JobAlertSubscription subscription, CancellationToken cancellationToken = default)
        {
            Subscriptions.Add(subscription);
            return Task.CompletedTask;
        }

        public Task UpdateSubscriptionAsync(JobAlertSubscription subscription, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task DeleteSubscriptionAsync(JobAlertSubscription subscription, CancellationToken cancellationToken = default)
        {
            Subscriptions.Remove(subscription);
            return Task.CompletedTask;
        }

        public Task AddRunAsync(JobAlertRun run, CancellationToken cancellationToken = default)
        {
            Runs.Add(run);
            return Task.CompletedTask;
        }

        public Task UpdateRunAsync(JobAlertRun run, CancellationToken cancellationToken = default) => Task.CompletedTask;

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
            if (subscriptionId.HasValue)
                query = query.Where(x => x.JobAlertSubscriptionId == subscriptionId.Value);
            return Task.FromResult<(IReadOnlyList<JobAlertDelivery>, int, string?)>((query.Take(first).ToList(), query.Count(), null));
        }

        public Task AddDeliveryAsync(JobAlertDelivery delivery, CancellationToken cancellationToken = default)
        {
            Deliveries.Add(delivery);
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryJobPostingRepository : IJobPostingRepository
    {
        public readonly List<JobPosting> Jobs = new();

        public Task AddAsync(JobPosting jobPosting, CancellationToken cancellationToken = default)
        {
            Jobs.Add(jobPosting);
            return Task.CompletedTask;
        }

        public Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(Jobs.FirstOrDefault(x => x.Id == id));

        public Task<IReadOnlyList<JobPosting>> GetPublishedPostingsAsync(DateTime? sinceUtc = null, int limit = 1000, CancellationToken cancellationToken = default)
        {
            var filtered = Jobs
                .Where(j => j.Status == DraftStatus.Published && (sinceUtc == null || (j.UpdatedAt ?? j.PostedAt ?? j.CreatedAt) >= sinceUtc.Value))
                .Take(limit)
                .ToList();
            return Task.FromResult<IReadOnlyList<JobPosting>>(filtered);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class ConfigurableBlockedEmployerProvider : ICandidateBlockedEmployerProvider
    {
        public readonly HashSet<(Guid CandidateId, Guid OrgId)> Blocked = new();

        public Task<bool> IsEmployerBlockedAsync(Guid candidateProfileId, Guid organisationId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Blocked.Contains((candidateProfileId, organisationId)));
    }

    private static JobPosting CreatePublishedJob(Guid orgId, string title, string description = "Job description")
    {
        var job = JobPosting.Create(orgId, title, description, EngagementMode.FullTime);
        job.Submit();
        job.Publish();
        return job;
    }

    [Fact]
    public async Task HappyPath_EvaluatesAlert_QueuesDelivery_AdvancesWatermark()
    {
        var alertRepo = new InMemoryJobAlertRepository();
        var jobRepo = new InMemoryJobPostingRepository();
        var blockedProvider = new ConfigurableBlockedEmployerProvider();

        var candidateId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var baseTime = new DateTime(2026, 10, 14, 10, 0, 0, DateTimeKind.Utc);

        var sub = JobAlertSubscription.Create(
            candidateId,
            "{\"keywords\":\"Driver\"}",
            name: "Driver Alert",
            channel: AlertChannel.WhatsApp,
            frequency: AlertFrequency.Instant,
            createdAt: baseTime);
        alertRepo.Subscriptions.Add(sub);

        // Add a published job created after watermark
        var job = CreatePublishedJob(orgId, "Heavy Driver Needed");
        jobRepo.Jobs.Add(job);

        var service = new JobAlertEvaluationService(alertRepo, jobRepo, blockedProvider, NullLogger<JobAlertEvaluationService>.Instance);
        var evalTime = baseTime.AddHours(1);

        var result = await service.EvaluateAlertsAsync(new JobAlertEvaluationCommand(EvaluationTimeUtc: evalTime));

        Assert.Equal(1, result.SubscriptionsEvaluated);
        Assert.Equal(1, result.TotalMatchesFound);
        Assert.Equal(1, result.TotalDeliveriesQueued);
        Assert.Single(alertRepo.Deliveries);
        Assert.Equal(job.Id, alertRepo.Deliveries[0].JobPostingId);
        Assert.Equal(evalTime, sub.Watermark);
    }

    [Fact]
    public async Task DeliveryDedupe_PreventsDuplicateNotification()
    {
        var alertRepo = new InMemoryJobAlertRepository();
        var jobRepo = new InMemoryJobPostingRepository();
        var blockedProvider = new ConfigurableBlockedEmployerProvider();

        var candidateId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var evalTime = new DateTime(2026, 10, 14, 11, 0, 0, DateTimeKind.Utc);

        var sub = JobAlertSubscription.Create(
            candidateId,
            "{\"keywords\":\"Plumber\"}",
            channel: AlertChannel.Sms,
            createdAt: evalTime.AddHours(-1));
        alertRepo.Subscriptions.Add(sub);

        var job = CreatePublishedJob(orgId, "Experienced Plumber");
        jobRepo.Jobs.Add(job);

        var service = new JobAlertEvaluationService(alertRepo, jobRepo, blockedProvider, NullLogger<JobAlertEvaluationService>.Instance);

        // First run queues delivery
        var result1 = await service.EvaluateAlertsAsync(new JobAlertEvaluationCommand(EvaluationTimeUtc: evalTime));
        Assert.Equal(1, result1.TotalDeliveriesQueued);

        // Reset watermark to allow re-checking same job
        sub.AdvanceWatermark(evalTime.AddHours(-1));

        // Second run on same window skips due to dedupe
        var result2 = await service.EvaluateAlertsAsync(new JobAlertEvaluationCommand(EvaluationTimeUtc: evalTime));
        Assert.Equal(0, result2.TotalDeliveriesQueued);
        Assert.Equal(1, result2.SkippedAlreadyDelivered);
        Assert.Single(alertRepo.Deliveries);
    }

    [Fact]
    public async Task BlockedEmployer_ExcludesJobFromDelivery()
    {
        var alertRepo = new InMemoryJobAlertRepository();
        var jobRepo = new InMemoryJobPostingRepository();
        var blockedProvider = new ConfigurableBlockedEmployerProvider();

        var candidateId = Guid.NewGuid();
        var blockedOrgId = Guid.NewGuid();
        var evalTime = new DateTime(2026, 10, 14, 12, 0, 0, DateTimeKind.Utc);

        var sub = JobAlertSubscription.Create(
            candidateId,
            "{\"keywords\":\"Chef\"}",
            createdAt: evalTime.AddHours(-1));
        alertRepo.Subscriptions.Add(sub);

        var job = CreatePublishedJob(blockedOrgId, "Head Chef");
        jobRepo.Jobs.Add(job);

        // Block this employer
        blockedProvider.Blocked.Add((candidateId, blockedOrgId));

        var service = new JobAlertEvaluationService(alertRepo, jobRepo, blockedProvider, NullLogger<JobAlertEvaluationService>.Instance);
        var result = await service.EvaluateAlertsAsync(new JobAlertEvaluationCommand(EvaluationTimeUtc: evalTime));

        Assert.Equal(0, result.TotalDeliveriesQueued);
        Assert.Equal(1, result.SkippedBlockedEmployers);
        Assert.Empty(alertRepo.Deliveries);
    }

    [Fact]
    public async Task QuietHours_SkipsAlertEvaluation()
    {
        var alertRepo = new InMemoryJobAlertRepository();
        var jobRepo = new InMemoryJobPostingRepository();
        var blockedProvider = new ConfigurableBlockedEmployerProvider();

        var candidateId = Guid.NewGuid();
        var orgId = Guid.NewGuid();

        // 22:00 to 08:00 IST quiet hours
        var sub = JobAlertSubscription.Create(
            candidateId,
            "{\"keywords\":\"Security\"}",
            quietHoursStart: "22:00",
            quietHoursEnd: "08:00");
        alertRepo.Subscriptions.Add(sub);

        var job = CreatePublishedJob(orgId, "Security Guard");
        jobRepo.Jobs.Add(job);

        // 23:30 IST = 18:00 UTC (inside quiet hours)
        var nightTimeUtc = new DateTime(2026, 10, 14, 18, 0, 0, DateTimeKind.Utc);

        var service = new JobAlertEvaluationService(alertRepo, jobRepo, blockedProvider, NullLogger<JobAlertEvaluationService>.Instance);
        var result = await service.EvaluateAlertsAsync(new JobAlertEvaluationCommand(EvaluationTimeUtc: nightTimeUtc));

        Assert.Equal(0, result.SubscriptionsEvaluated);
        Assert.Equal(1, result.SkippedQuietHours);
        Assert.Empty(alertRepo.Deliveries);
    }
}
