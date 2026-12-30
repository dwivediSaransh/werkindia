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

public sealed class SavedJobServiceTests
{
    private sealed class InMemorySavedJobRepository : ISavedJobRepository
    {
        private readonly List<SavedJob> _store = new();

        public Dictionary<Guid, Guid> Profiles { get; } = new();

        public Task<Guid?> FindProfileIdAsync(Guid userAccountId, CancellationToken cancellationToken) =>
            Task.FromResult(Profiles.TryGetValue(userAccountId, out var id) ? (Guid?)id : null);

        public Task<bool> IsOpenPostingAsync(Guid jobPostingId, CancellationToken cancellationToken) =>
            Task.FromResult(true);

        public Task<bool> ExistsAsync(Guid candidateProfileId, Guid jobPostingId) =>
            Task.FromResult(_store.Any(x => x.CandidateProfileId == candidateProfileId && x.JobPostingId == jobPostingId));

        public async Task<bool> TryAddAsync(SavedJob savedJob, CancellationToken cancellationToken)
        {
            if (await ExistsAsync(savedJob.CandidateProfileId, savedJob.JobPostingId)) return false;
            _store.Add(savedJob);
            return true;
        }

        public Task<bool> RemoveAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken cancellationToken) =>
            Task.FromResult(_store.RemoveAll(x => x.CandidateProfileId == candidateProfileId && x.JobPostingId == jobPostingId) > 0);

        public Task<IReadOnlyList<SavedJob>> GetByCandidateAsync(
            Guid candidateProfileId, int skip, int take, CancellationToken cancellationToken = default)
        {
            var items = _store
                .Where(x => x.CandidateProfileId == candidateProfileId)
                .OrderByDescending(x => x.SavedAt)
                .Skip(skip)
                .Take(take)
                .ToList();
            return Task.FromResult<IReadOnlyList<SavedJob>>(items);
        }

        public Task<int> CountByCandidateAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
        {
            var count = _store.Count(x => x.CandidateProfileId == candidateProfileId);
            return Task.FromResult(count);
        }
    }

    [Fact]
    public async Task SaveJobAsync_WhenNotSaved_SavesSuccessfully()
    {
        var repo = new InMemorySavedJobRepository();
        var service = new SavedJobService(repo, NullLogger<SavedJobService>.Instance);
        var user = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        repo.Profiles[user] = candidateId;
        var jobId = Guid.NewGuid();

        var result = await service.SaveJobAsync(user, new SaveJobRequest(user, jobId));

        Assert.True(result.Success);
        Assert.False(result.AlreadySaved);
        Assert.True(await repo.ExistsAsync(candidateId, jobId));
    }

    [Fact]
    public async Task SaveJobAsync_WhenAlreadySaved_IsIdempotent()
    {
        var repo = new InMemorySavedJobRepository();
        var service = new SavedJobService(repo, NullLogger<SavedJobService>.Instance);
        var user = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        repo.Profiles[user] = candidateId;
        var jobId = Guid.NewGuid();

        await service.SaveJobAsync(user, new SaveJobRequest(candidateId, jobId));
        var secondResult = await service.SaveJobAsync(user, new SaveJobRequest(candidateId, jobId));

        Assert.True(secondResult.Success);
        Assert.True(secondResult.AlreadySaved);
        Assert.Equal(1, await repo.CountByCandidateAsync(candidateId));
    }

    [Fact]
    public async Task UnsaveJobAsync_WhenSaved_UnsavesSuccessfully()
    {
        var repo = new InMemorySavedJobRepository();
        var service = new SavedJobService(repo, NullLogger<SavedJobService>.Instance);
        var user = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        repo.Profiles[user] = candidateId;
        var jobId = Guid.NewGuid();

        await service.SaveJobAsync(user, new SaveJobRequest(candidateId, jobId));
        var unsaveResult = await service.UnsaveJobAsync(user, new UnsaveJobRequest(candidateId, jobId));

        Assert.True(unsaveResult.Success);
        Assert.True(unsaveResult.WasSaved);
        Assert.False(await repo.ExistsAsync(candidateId, jobId));
    }

    [Fact]
    public async Task UnsaveJobAsync_WhenNotSaved_IsIdempotent()
    {
        var repo = new InMemorySavedJobRepository();
        var service = new SavedJobService(repo, NullLogger<SavedJobService>.Instance);
        var user = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        repo.Profiles[user] = candidateId;
        var jobId = Guid.NewGuid();

        var unsaveResult = await service.UnsaveJobAsync(user, new UnsaveJobRequest(candidateId, jobId));

        Assert.True(unsaveResult.Success);
        Assert.False(unsaveResult.WasSaved);
    }

    [Fact]
    public async Task GetMySavedJobsAsync_ReturnsCandidateScopedJobsWithPaging()
    {
        var repo = new InMemorySavedJobRepository();
        var service = new SavedJobService(repo, NullLogger<SavedJobService>.Instance);
        var user = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        repo.Profiles[user] = candidateId;
        var otherUser = Guid.NewGuid();
        var otherCandidateId = Guid.NewGuid();
        repo.Profiles[otherUser] = otherCandidateId;

        for (int i = 0; i < 5; i++)
        {
            await service.SaveJobAsync(user, new SaveJobRequest(candidateId, Guid.NewGuid()));
        }
        await service.SaveJobAsync(otherUser, new SaveJobRequest(otherCandidateId, Guid.NewGuid()));

        var page1 = await service.GetMySavedJobsAsync(user, candidateId, first: 3);

        Assert.True(page1.Success);
        Assert.Equal(5, page1.TotalCount);
        Assert.Equal(3, page1.Items.Count);
        Assert.NotNull(page1.NextCursor);

        var page2 = await service.GetMySavedJobsAsync(user, candidateId, first: 3, after: page1.NextCursor);

        Assert.True(page2.Success);
        Assert.Equal(2, page2.Items.Count);
        Assert.Null(page2.NextCursor);
    }

    [Fact]
    public async Task ValidationErrors_WhenEmptyGuidPassed_ReturnsFail()
    {
        var repo = new InMemorySavedJobRepository();
        var service = new SavedJobService(repo, NullLogger<SavedJobService>.Instance);

        var saveResult = await service.SaveJobAsync(Guid.NewGuid(), new SaveJobRequest(Guid.Empty, Guid.NewGuid()));
        Assert.False(saveResult.Success);
        Assert.Equal(SavedJobErrorCodes.ValidationFailed, saveResult.ErrorCode);

        var unsaveResult = await service.UnsaveJobAsync(Guid.NewGuid(), new UnsaveJobRequest(Guid.NewGuid(), Guid.Empty));
        Assert.False(unsaveResult.Success);
        Assert.Equal(SavedJobErrorCodes.ValidationFailed, unsaveResult.ErrorCode);
    }
}

public sealed class UnifiedNotificationDeliveryServiceTests
{
    [Fact]
    public async Task UnifiedNotificationDeliveryService_RecordsOperationalMetrics_NotificationFailureOnProviderFailure()
    {
        // IW8-243: a provider dispatch failure must increment NotificationFailureCount via the real recorder.
        var repo = new InMemoryNotificationDeliveryRepository();
        var dispatcher = new MockNotificationDispatcher
        {
            NextSuccess = false,
            NextErrorCode = "PROVIDER_RATE_LIMIT",
            NextErrorMessage = "Carrier rate limit exceeded."
        };
        var metrics = new IndiaWorks.Application.Features.E14.Implement.OperationalMetricsService();
        var service = new UnifiedNotificationDeliveryService(
            repo,
            dispatcher,
            NullLogger<UnifiedNotificationDeliveryService>.Instance,
            timeProvider: null,
            metrics);

        var request = new NotificationDeliveryRequest(
            CandidateProfileId: Guid.NewGuid(),
            Purpose: "JOB_ALERT",
            Channel: "WHATSAPP",
            RecipientAddress: "+919****3210",
            TemplateId: "tpl_whatsapp");

        var result = await service.DeliverAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("PROVIDER_RATE_LIMIT", result.ErrorCode);
        Assert.Equal(1, metrics.Snapshot().NotificationFailureCount);
    }

    private sealed class InMemoryNotificationDeliveryRepository : INotificationDeliveryRepository
    {
        public readonly List<NotificationPreference> Preferences = new();
        public readonly List<NotificationDelivery> Deliveries = new();

        public Task<NotificationPreference?> GetPreferenceAsync(
            Guid candidateProfileId, string purpose, string channel, CancellationToken cancellationToken = default)
        {
            var item = Preferences.FirstOrDefault(
                x => x.CandidateProfileId == candidateProfileId &&
                     x.Purpose.Equals(purpose, StringComparison.OrdinalIgnoreCase) &&
                     x.Channel.Equals(channel, StringComparison.OrdinalIgnoreCase));
            return Task.FromResult(item);
        }

        public Task AddPreferenceAsync(NotificationPreference preference, CancellationToken cancellationToken = default)
        {
            Preferences.Add(preference);
            return Task.CompletedTask;
        }

        public Task UpdatePreferenceAsync(NotificationPreference preference, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<NotificationDelivery?> GetDeliveryByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var item = Deliveries.FirstOrDefault(x => x.Id == id);
            return Task.FromResult(item);
        }

        public Task<NotificationDelivery?> GetDeliveryByProviderMessageIdAsync(string providerMessageId, CancellationToken cancellationToken = default)
        {
            var item = Deliveries.FirstOrDefault(x => x.ProviderMessageId == providerMessageId);
            return Task.FromResult(item);
        }

        public Task AddDeliveryAsync(NotificationDelivery delivery, CancellationToken cancellationToken = default)
        {
            Deliveries.Add(delivery);
            return Task.CompletedTask;
        }

        public Task UpdateDeliveryAsync(NotificationDelivery delivery, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<NotificationDelivery>> GetInAppDeliveriesByCandidateAsync(
            Guid candidateProfileId, bool unreadOnly = false, CancellationToken cancellationToken = default)
        {
            var matchingPrefIds = Preferences
                .Where(p => p.CandidateProfileId == candidateProfileId)
                .Select(p => p.Id)
                .ToHashSet();

            var list = Deliveries
                .Where(d => matchingPrefIds.Contains(d.NotificationPreferenceId) && d.Channel == "in-app")
                .AsEnumerable();

            if (unreadOnly)
            {
                list = list.Where(d => d.Status != "OPENED" && d.Status != "CLICKED" && d.OpenedAt == null);
            }

            return Task.FromResult<IReadOnlyList<NotificationDelivery>>(list.OrderByDescending(x => x.CreatedAt).ToList());
        }

        public Task<IReadOnlyList<NotificationDelivery>> GetInAppDeliveriesByOrganisationAsync(
            Guid organisationId, bool unreadOnly = false, CancellationToken cancellationToken = default)
        {
            var matchingPrefIds = Preferences
                .Where(p => p.CandidateProfileId == organisationId)
                .Select(p => p.Id)
                .ToHashSet();

            var list = Deliveries
                .Where(d => matchingPrefIds.Contains(d.NotificationPreferenceId) && d.Channel == "in-app")
                .AsEnumerable();

            if (unreadOnly)
            {
                list = list.Where(d => d.Status != "OPENED" && d.Status != "CLICKED" && d.OpenedAt == null);
            }

            return Task.FromResult<IReadOnlyList<NotificationDelivery>>(list.OrderByDescending(x => x.CreatedAt).ToList());
        }

        public Task<bool> MarkDeliveryReadAsync(
            Guid deliveryId, DateTime? readAt = null, CancellationToken cancellationToken = default)
        {
            var d = Deliveries.FirstOrDefault(x => x.Id == deliveryId);
            if (d == null) return Task.FromResult(false);
            d.MarkOpened(readAt ?? DateTime.UtcNow);
            return Task.FromResult(true);
        }
    }

    private sealed class MockNotificationDispatcher : IndiaWorks.Application.Features.E09.Create.INotificationDispatcher
    {
        public bool NextSuccess { get; set; } = true;
        public string NextProviderMessageId { get; set; } = "prov-msg-123";
        public string? NextErrorCode { get; set; }
        public string? NextErrorMessage { get; set; }
        public IndiaWorks.Application.Features.E09.Create.NotificationMessage? LastDispatchedMessage { get; private set; }

        public Task<IndiaWorks.Application.Features.E09.Create.NotificationDispatchResult> DispatchAsync(
            IndiaWorks.Application.Features.E09.Create.NotificationMessage message, CancellationToken cancellationToken = default)
        {
            LastDispatchedMessage = message;

            if (NextSuccess)
            {
                return Task.FromResult(IndiaWorks.Application.Features.E09.Create.NotificationDispatchResult.Ok(NextProviderMessageId));
            }

            return Task.FromResult(IndiaWorks.Application.Features.E09.Create.NotificationDispatchResult.Fail(
                NextErrorCode ?? "PROVIDER_FAILURE",
                NextErrorMessage ?? "Dispatch failed"));
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    [Fact]
    public async Task DeliverAsync_HappyPath_RendersTemplateDispatchesAndMarksSent()
    {
        var repo = new InMemoryNotificationDeliveryRepository();
        var dispatcher = new MockNotificationDispatcher();
        var service = new UnifiedNotificationDeliveryService(repo, dispatcher, NullLogger<UnifiedNotificationDeliveryService>.Instance);

        var request = new NotificationDeliveryRequest(
            CandidateProfileId: Guid.NewGuid(),
            Purpose: "JOB_ALERT",
            Channel: "EMAIL",
            RecipientAddress: "candidate@example.com",
            TemplateId: "tpl_job_match",
            TemplateParameters: new Dictionary<string, string>
            {
                ["JobTitle"] = "CNC Lathe Operator",
                ["City"] = "Pune"
            },
            RawTemplateBody: "New job match: {JobTitle} in {City}");

        var result = await service.DeliverAsync(request);

        Assert.True(result.IsSuccess);
        Assert.Equal("SENT", result.Status);
        Assert.Equal("prov-msg-123", result.ProviderMessageId);
        Assert.NotNull(result.DeliveryId);

        Assert.Single(repo.Deliveries);
        var delivery = repo.Deliveries[0];
        Assert.Equal("SENT", delivery.Status);
        Assert.Equal("prov-msg-123", delivery.ProviderMessageId);

        Assert.NotNull(dispatcher.LastDispatchedMessage);
        Assert.Equal("New job match: CNC Lathe Operator in Pune", dispatcher.LastDispatchedMessage.RenderedBody);
    }

    [Theory]
    [InlineData("00000000-0000-0000-0000-000000000000", "JOB_ALERT", "EMAIL", "test@example.com", "tpl_1")]
    [InlineData("11111111-1111-1111-1111-111111111111", "", "EMAIL", "test@example.com", "tpl_1")]
    [InlineData("11111111-1111-1111-1111-111111111111", "JOB_ALERT", "", "test@example.com", "tpl_1")]
    [InlineData("11111111-1111-1111-1111-111111111111", "JOB_ALERT", "EMAIL", "", "tpl_1")]
    [InlineData("11111111-1111-1111-1111-111111111111", "JOB_ALERT", "EMAIL", "test@example.com", "")]
    public async Task DeliverAsync_InvalidInputs_ReturnsValidationFailed(
        string candidateIdStr, string purpose, string channel, string recipient, string templateId)
    {
        var repo = new InMemoryNotificationDeliveryRepository();
        var dispatcher = new MockNotificationDispatcher();
        var service = new UnifiedNotificationDeliveryService(repo, dispatcher, NullLogger<UnifiedNotificationDeliveryService>.Instance);

        var request = new NotificationDeliveryRequest(
            CandidateProfileId: Guid.Parse(candidateIdStr),
            Purpose: purpose,
            Channel: channel,
            RecipientAddress: recipient,
            TemplateId: templateId);

        var result = await service.DeliverAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("VALIDATION_FAILED", result.ErrorCode);
    }

    [Fact]
    public async Task DeliverAsync_WhenCandidateOptedOut_ReturnsChannelNotOptedIn()
    {
        var repo = new InMemoryNotificationDeliveryRepository();
        var dispatcher = new MockNotificationDispatcher();
        var service = new UnifiedNotificationDeliveryService(repo, dispatcher, NullLogger<UnifiedNotificationDeliveryService>.Instance);

        var candidateId = Guid.NewGuid();
        var pref = NotificationPreference.Create(candidateId, "JOB_ALERT", "email", isOptIn: false);
        await repo.AddPreferenceAsync(pref);

        var request = new NotificationDeliveryRequest(
            CandidateProfileId: candidateId,
            Purpose: "JOB_ALERT",
            Channel: "email",
            RecipientAddress: "opted_out@example.com",
            TemplateId: "tpl_1");

        var result = await service.DeliverAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("CHANNEL_NOT_OPTED_IN", result.ErrorCode);
        Assert.Null(dispatcher.LastDispatchedMessage);
    }

    [Fact]
    public async Task DeliverAsync_DuringQuietHours_QueuesNotificationWithoutDispatching()
    {
        var repo = new InMemoryNotificationDeliveryRepository();
        var dispatcher = new MockNotificationDispatcher();

        // 17:30 UTC = 23:00 IST (Asia/Kolkata +05:30)
        var utcNow = new DateTimeOffset(2026, 10, 19, 17, 30, 0, TimeSpan.Zero);
        var clock = new FixedTimeProvider(utcNow);
        var service = new UnifiedNotificationDeliveryService(repo, dispatcher, NullLogger<UnifiedNotificationDeliveryService>.Instance, clock);

        var request = new NotificationDeliveryRequest(
            CandidateProfileId: Guid.NewGuid(),
            Purpose: "JOB_ALERT",
            Channel: "SMS",
            RecipientAddress: "+919876543210",
            TemplateId: "tpl_sms",
            QuietHoursStart: "22:00",
            QuietHoursEnd: "07:00",
            Timezone: "Asia/Kolkata",
            BypassQuietHours: false);

        var result = await service.DeliverAsync(request);

        Assert.True(result.IsSuccess);
        Assert.Equal("QUEUED", result.Status);
        Assert.Equal("QUIET_HOURS_ACTIVE", result.ErrorCode);
        Assert.Null(dispatcher.LastDispatchedMessage);

        Assert.Single(repo.Deliveries);
        Assert.Equal("QUEUED", repo.Deliveries[0].Status);
    }

    [Fact]
    public async Task DeliverAsync_DuringQuietHoursWithBypass_DispatchesImmediately()
    {
        var repo = new InMemoryNotificationDeliveryRepository();
        var dispatcher = new MockNotificationDispatcher();

        // 17:30 UTC = 23:00 IST
        var utcNow = new DateTimeOffset(2026, 10, 19, 17, 30, 0, TimeSpan.Zero);
        var clock = new FixedTimeProvider(utcNow);
        var service = new UnifiedNotificationDeliveryService(repo, dispatcher, NullLogger<UnifiedNotificationDeliveryService>.Instance, clock);

        var request = new NotificationDeliveryRequest(
            CandidateProfileId: Guid.NewGuid(),
            Purpose: "OTP_VERIFICATION",
            Channel: "SMS",
            RecipientAddress: "+919876543210",
            TemplateId: "tpl_otp",
            QuietHoursStart: "22:00",
            QuietHoursEnd: "07:00",
            Timezone: "Asia/Kolkata",
            BypassQuietHours: true);

        var result = await service.DeliverAsync(request);

        Assert.True(result.IsSuccess);
        Assert.Equal("SENT", result.Status);
        Assert.NotNull(dispatcher.LastDispatchedMessage);
    }

    [Fact]
    public async Task DeliverAsync_ProviderFailure_MarksDeliveryFailed()
    {
        var repo = new InMemoryNotificationDeliveryRepository();
        var dispatcher = new MockNotificationDispatcher
        {
            NextSuccess = false,
            NextErrorCode = "PROVIDER_RATE_LIMIT",
            NextErrorMessage = "Carrier rate limit exceeded."
        };

        var service = new UnifiedNotificationDeliveryService(repo, dispatcher, NullLogger<UnifiedNotificationDeliveryService>.Instance);

        var request = new NotificationDeliveryRequest(
            CandidateProfileId: Guid.NewGuid(),
            Purpose: "JOB_ALERT",
            Channel: "WHATSAPP",
            RecipientAddress: "+919876543210",
            TemplateId: "tpl_whatsapp");

        var result = await service.DeliverAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal("PROVIDER_RATE_LIMIT", result.ErrorCode);
        Assert.Equal("Carrier rate limit exceeded.", result.ErrorMessage);

        Assert.Single(repo.Deliveries);
        var delivery = repo.Deliveries[0];
        Assert.Equal("FAILED", delivery.Status);
        Assert.Equal("Carrier rate limit exceeded.", delivery.ErrorMessage);
    }

    [Fact]
    public async Task UpdateDeliveryStatusAsync_AdvancesLifecycleThroughDeliveredOpenedClicked()
    {
        var repo = new InMemoryNotificationDeliveryRepository();
        var dispatcher = new MockNotificationDispatcher();
        var service = new UnifiedNotificationDeliveryService(repo, dispatcher, NullLogger<UnifiedNotificationDeliveryService>.Instance);

        var pref = NotificationPreference.Create(Guid.NewGuid(), "ALERT", "email", true);
        await repo.AddPreferenceAsync(pref);

        var delivery = NotificationDelivery.Create(pref.Id, "email", "SENT", "prov-999");
        await repo.AddDeliveryAsync(delivery);

        // DELIVERED
        var res1 = await service.UpdateDeliveryStatusAsync(new UpdateDeliveryStatusRequest(
            ProviderMessageId: "prov-999",
            Status: "DELIVERED"));
        Assert.True(res1.IsSuccess);
        Assert.Equal("DELIVERED", delivery.Status);
        Assert.NotNull(delivery.DeliveredAt);

        // OPENED
        var res2 = await service.UpdateDeliveryStatusAsync(new UpdateDeliveryStatusRequest(
            DeliveryId: delivery.Id,
            Status: "OPENED"));
        Assert.True(res2.IsSuccess);
        Assert.Equal("OPENED", delivery.Status);
        Assert.NotNull(delivery.OpenedAt);

        // CLICKED
        var res3 = await service.UpdateDeliveryStatusAsync(new UpdateDeliveryStatusRequest(
            DeliveryId: delivery.Id,
            Status: "CLICKED"));
        Assert.True(res3.IsSuccess);
        Assert.Equal("CLICKED", delivery.Status);
        Assert.NotNull(delivery.ClickedAt);
    }
}
