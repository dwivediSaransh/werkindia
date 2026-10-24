namespace IndiaWorks.Application.Features.E14.Implement;

/// <summary>
/// Contract for recording the four operational metrics of IW8-243.
/// Implementations are thread-safe and hold only numeric counters.
/// </summary>
public interface IOperationalMetrics
{
    void RecordWebhookRetry();

    void RecordNotificationFailure();

    void RecordPromotionActive();

    void RecordEntitlementDenial();
}
