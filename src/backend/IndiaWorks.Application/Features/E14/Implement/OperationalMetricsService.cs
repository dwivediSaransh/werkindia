using System.Threading;

namespace IndiaWorks.Application.Features.E14.Implement;

/// <summary>
/// In-memory, thread-safe recorder for the four operational metrics owned by
/// IW8-243 (webhook retries, notification failures, promotions activated, and
/// entitlement denials). The service holds only numeric counters and exposes a
/// read-only <see cref="OperationalMetrics"/> snapshot; it writes no schema,
/// table, or audit record, and it never stores sensitive payloads.
/// </summary>
public sealed class OperationalMetricsService : IOperationalMetrics
{
    private int _webhookRetryCount;
    private int _notificationFailureCount;
    private int _promotionActiveCount;
    private int _entitlementDenialCount;

    public void RecordWebhookRetry() => Interlocked.Increment(ref _webhookRetryCount);

    public void RecordNotificationFailure() => Interlocked.Increment(ref _notificationFailureCount);

    public void RecordPromotionActive() => Interlocked.Increment(ref _promotionActiveCount);

    public void RecordEntitlementDenial() => Interlocked.Increment(ref _entitlementDenialCount);

    public OperationalMetrics Snapshot()
    {
        return new OperationalMetrics
        {
            WebhookRetryCount = Volatile.Read(ref _webhookRetryCount),
            NotificationFailureCount = Volatile.Read(ref _notificationFailureCount),
            PromotionActiveCount = Volatile.Read(ref _promotionActiveCount),
            EntitlementDenialCount = Volatile.Read(ref _entitlementDenialCount),
        };
    }
}
