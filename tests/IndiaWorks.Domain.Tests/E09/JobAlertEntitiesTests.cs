using System;
using System.Linq;
using IndiaWorks.Domain.E09;
using Xunit;

namespace IndiaWorks.Domain.Tests.E09;

public sealed class JobAlertEntitiesTests
{
    [Fact]
    public void Subscription_Create_ValidParameters_InitializesCorrectly()
    {
        var candidateId = Guid.NewGuid();
        var searchId = Guid.NewGuid();
        var filter = "{\"keywords\":\"Welder\",\"cities\":[\"Chennai\"]}";

        var sub = JobAlertSubscription.Create(
            candidateId,
            filter,
            savedJobSearchId: searchId,
            name: "Welder Jobs Chennai",
            channel: AlertChannel.WhatsApp,
            frequency: AlertFrequency.Daily,
            timezone: "Asia/Kolkata",
            quietHoursStart: "22:00",
            quietHoursEnd: "08:00");

        Assert.NotEqual(Guid.Empty, sub.Id);
        Assert.Equal(candidateId, sub.CandidateProfileId);
        Assert.Equal(searchId, sub.SavedJobSearchId);
        Assert.Equal("Welder Jobs Chennai", sub.Name);
        Assert.Equal(filter, sub.FilterJson);
        Assert.Equal(AlertChannel.WhatsApp, sub.Channel);
        Assert.Equal(AlertFrequency.Daily, sub.Frequency);
        Assert.True(sub.IsActive);
        Assert.Equal("Asia/Kolkata", sub.Timezone);
        Assert.Equal("22:00", sub.QuietHoursStart);
        Assert.Equal("08:00", sub.QuietHoursEnd);
        Assert.NotNull(sub.Watermark);
        Assert.Equal(0, sub.ConsecutiveFailureCount);
    }

    [Fact]
    public void Subscription_InvalidChannelOrFrequency_ThrowsArgumentException()
    {
        var candidateId = Guid.NewGuid();
        var filter = "{\"keywords\":\"Carpenter\"}";

        Assert.Throws<ArgumentException>(() =>
            JobAlertSubscription.Create(candidateId, filter, channel: "INVALID_CHANNEL"));

        Assert.Throws<ArgumentException>(() =>
            JobAlertSubscription.Create(candidateId, filter, frequency: "INVALID_FREQ"));
    }

    [Fact]
    public void Subscription_QuietHours_EvaluatesOvernightAndDayIntervals()
    {
        var candidateId = Guid.NewGuid();
        var filter = "{\"keywords\":\"Driver\"}";

        // Overnight quiet hours: 22:00 to 08:00 IST (+05:30)
        var sub = JobAlertSubscription.Create(
            candidateId,
            filter,
            quietHoursStart: "22:00",
            quietHoursEnd: "08:00");

        // 23:30 IST = 18:00 UTC -> inside quiet hours
        var timeInQuietHoursUtc = new DateTime(2026, 10, 14, 18, 0, 0, DateTimeKind.Utc);
        Assert.True(sub.IsInQuietHours(timeInQuietHoursUtc));

        // 02:00 IST = 20:30 UTC -> inside quiet hours
        var earlyMorningIstUtc = new DateTime(2026, 10, 14, 20, 30, 0, DateTimeKind.Utc);
        Assert.True(sub.IsInQuietHours(earlyMorningIstUtc));

        // 14:00 IST = 08:30 UTC -> outside quiet hours
        var daytimeIstUtc = new DateTime(2026, 10, 14, 8, 30, 0, DateTimeKind.Utc);
        Assert.False(sub.IsInQuietHours(daytimeIstUtc));
    }

    [Fact]
    public void Subscription_AdvanceWatermark_And_RecordOutcomes()
    {
        var candidateId = Guid.NewGuid();
        var sub = JobAlertSubscription.Create(candidateId, "{\"keywords\":\"Security\"}");

        var initialWatermark = sub.Watermark!.Value;
        var advanced = initialWatermark.AddHours(2);
        sub.AdvanceWatermark(advanced);
        Assert.Equal(advanced, sub.Watermark);

        // Failures
        sub.RecordDeliveryFailure();
        Assert.Equal(1, sub.ConsecutiveFailureCount);
        sub.RecordDeliveryFailure();
        Assert.Equal(2, sub.ConsecutiveFailureCount);

        // Success resets failures
        var deliveredAt = DateTime.UtcNow;
        sub.RecordDeliverySuccess(deliveredAt);
        Assert.Equal(0, sub.ConsecutiveFailureCount);
        Assert.Equal(deliveredAt, sub.LastDeliveredAt);
    }

    [Fact]
    public void Run_StartAndComplete_TracksStateCorrectly()
    {
        var subId = Guid.NewGuid();
        var from = DateTime.UtcNow.AddHours(-1);
        var to = DateTime.UtcNow;

        var run = JobAlertRun.Start(subId, from, to);
        Assert.NotEqual(Guid.Empty, run.Id);
        Assert.Equal(subId, run.JobAlertSubscriptionId);
        Assert.Equal(AlertRunStatus.Started, run.Status);
        Assert.Equal(0, run.MatchedCount);

        run.Complete(5);
        Assert.Equal(AlertRunStatus.Completed, run.Status);
        Assert.Equal(5, run.MatchedCount);
        Assert.NotNull(run.CompletedAt);
        Assert.Null(run.ErrorCode);
    }

    [Fact]
    public void Run_Fail_RecordsErrorCode()
    {
        var subId = Guid.NewGuid();
        var run = JobAlertRun.Start(subId, null, DateTime.UtcNow);

        run.Fail("PROVIDER_FAILURE");
        Assert.Equal(AlertRunStatus.Failed, run.Status);
        Assert.Equal("PROVIDER_FAILURE", run.ErrorCode);
        Assert.NotNull(run.CompletedAt);
    }

    [Fact]
    public void Delivery_CreateAndMarkStatus_Lifecycle()
    {
        var runId = Guid.NewGuid();
        var subId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var jobId = Guid.NewGuid();
        var dedupeKey = JobAlertDelivery.BuildDedupeKey(jobId, AlertChannel.Sms, "20261014");

        var delivery = JobAlertDelivery.Create(
            runId,
            subId,
            candidateId,
            jobId,
            AlertChannel.Sms,
            dedupeKey);

        Assert.Equal(AlertDeliveryStatus.Queued, delivery.Status);
        Assert.Equal(dedupeKey, delivery.DeliveryWindowKey);

        delivery.MarkSent("msg-12345");
        Assert.Equal(AlertDeliveryStatus.Sent, delivery.Status);
        Assert.Equal("msg-12345", delivery.ProviderMessageId);
        Assert.NotNull(delivery.SentAt);

        delivery.MarkDelivered();
        Assert.Equal(AlertDeliveryStatus.Delivered, delivery.Status);
        Assert.NotNull(delivery.DeliveredAt);

        delivery.MarkOpened();
        Assert.Equal(AlertDeliveryStatus.Opened, delivery.Status);
        Assert.NotNull(delivery.OpenedAt);

        delivery.MarkClicked();
        Assert.Equal(AlertDeliveryStatus.Clicked, delivery.Status);
        Assert.NotNull(delivery.ClickedAt);
    }

    [Fact]
    public void DeliveryDedupe_GeneratesConsistentDeterministicKey()
    {
        var jobId = Guid.NewGuid();
        var key1 = JobAlertDelivery.BuildDedupeKey(jobId, AlertChannel.WhatsApp, "20261014_DAILY");
        var key2 = JobAlertDelivery.BuildDedupeKey(jobId, "whatsapp", "20261014_DAILY");

        Assert.Equal(key1, key2);
    }

    [Fact]
    public void Entities_ContainNoForbiddenSecretOrIdentityFields()
    {
        var entityTypes = new[] { typeof(JobAlertSubscription), typeof(JobAlertRun), typeof(JobAlertDelivery) };
        foreach (var type in entityTypes)
        {
            var propertyNames = type.GetProperties().Select(p => p.Name.ToLowerInvariant()).ToList();
            Assert.DoesNotContain("aadhaar", propertyNames);
            Assert.DoesNotContain("pan", propertyNames);
            Assert.DoesNotContain("password", propertyNames);
        }
    }
}
