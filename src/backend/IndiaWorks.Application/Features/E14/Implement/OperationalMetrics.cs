namespace IndiaWorks.Application.Features.E14.Implement;

/// <summary>
/// Read-only snapshot of operational metrics captured for the billing/payment and
/// notification telemetry surface. Values are counters only and never contain
/// candidate, payment, credential, or any other sensitive payload.
/// </summary>
public sealed record OperationalMetrics
{
    public int WebhookRetryCount { get; init; }

    public int NotificationFailureCount { get; init; }

    public int PromotionActiveCount { get; init; }

    public int EntitlementDenialCount { get; init; }
}
