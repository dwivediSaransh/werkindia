using IndiaWorks.Application.Features.E14.Implement;
using System.Threading.Tasks;
using Xunit;

namespace IndiaWorks.Application.Tests.E14.Implement;

/// <summary>
/// Verifies the IW8-243 operational metrics recorder: happy path (record and
/// snapshot) plus the expected failure/edge case (zero-count initial state and
/// thread-safe concurrent increments).
/// </summary>
public sealed class OperationalMetricsServiceTests
{
    [Fact]
    public void Snapshot_ReturnsZeroCounts_WhenNoMetricsRecorded()
    {
        var metrics = new OperationalMetricsService();
        var snapshot = metrics.Snapshot();

        Assert.Equal(0, snapshot.WebhookRetryCount);
        Assert.Equal(0, snapshot.NotificationFailureCount);
        Assert.Equal(0, snapshot.PromotionActiveCount);
        Assert.Equal(0, snapshot.EntitlementDenialCount);
    }

    [Fact]
    public void Record_IncrementsEachCounter_Independently()
    {
        var metrics = new OperationalMetricsService();
        metrics.RecordWebhookRetry();
        metrics.RecordWebhookRetry();
        metrics.RecordNotificationFailure();
        metrics.RecordPromotionActive();
        metrics.RecordEntitlementDenial();

        var snapshot = metrics.Snapshot();
        Assert.Equal(2, snapshot.WebhookRetryCount);
        Assert.Equal(1, snapshot.NotificationFailureCount);
        Assert.Equal(1, snapshot.PromotionActiveCount);
        Assert.Equal(1, snapshot.EntitlementDenialCount);
    }

    [Fact]
    public void Record_IsThreadSafe_WhenCalledConcurrently()
    {
        var metrics = new OperationalMetricsService();
        const int iterations = 1000;

        Parallel.For(0, iterations, _ => metrics.RecordWebhookRetry());

        var snapshot = metrics.Snapshot();
        Assert.Equal(iterations, snapshot.WebhookRetryCount);
    }

    [Fact]
    public void RecordWebhookRetry_IncrementsCounterOnce()
    {
        var metrics = new OperationalMetricsService();
        metrics.RecordWebhookRetry();

        Assert.Equal(1, metrics.Snapshot().WebhookRetryCount);
    }

    [Fact]
    public void RecordNotificationFailure_IncrementsCounterOnce()
    {
        var metrics = new OperationalMetricsService();
        metrics.RecordNotificationFailure();

        Assert.Equal(1, metrics.Snapshot().NotificationFailureCount);
    }

    [Fact]
    public void RecordPromotionActive_IncrementsCounterOnce()
    {
        var metrics = new OperationalMetricsService();
        metrics.RecordPromotionActive();

        Assert.Equal(1, metrics.Snapshot().PromotionActiveCount);
    }

    [Fact]
    public void RecordEntitlementDenial_IncrementsCounterOnce()
    {
        var metrics = new OperationalMetricsService();
        metrics.RecordEntitlementDenial();

        Assert.Equal(1, metrics.Snapshot().EntitlementDenialCount);
    }

    [Fact]
    public void Snapshot_ReturnsCorrectCounts_WhenAllMetricsRecorded()
    {
        var metrics = new OperationalMetricsService();
        metrics.RecordWebhookRetry();
        metrics.RecordWebhookRetry();
        metrics.RecordNotificationFailure();
        metrics.RecordPromotionActive();
        metrics.RecordPromotionActive();
        metrics.RecordPromotionActive();
        metrics.RecordEntitlementDenial();

        var snapshot = metrics.Snapshot();

        Assert.Equal(2, snapshot.WebhookRetryCount);
        Assert.Equal(1, snapshot.NotificationFailureCount);
        Assert.Equal(3, snapshot.PromotionActiveCount);
        Assert.Equal(1, snapshot.EntitlementDenialCount);
    }
}
