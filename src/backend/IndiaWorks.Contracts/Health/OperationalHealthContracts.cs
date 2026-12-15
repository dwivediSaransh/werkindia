using System;
using System.Collections.Generic;

namespace IndiaWorks.Contracts.Health;

public static class HealthStatusLevel
{
    public const string Healthy = "HEALTHY";
    public const string Degraded = "DEGRADED";
    public const string Unhealthy = "UNHEALTHY";

    public static bool IsValid(string? status) =>
        status == Healthy || status == Degraded || status == Unhealthy;
}

public sealed record ComponentHealthStatus(
    string ComponentName,
    string Status,
    double LatencyMs,
    string Details,
    IReadOnlyDictionary<string, double>? Metrics = null);

public sealed record OperationalAlertThreshold(
    string MetricName,
    double WarningThreshold,
    double CriticalThreshold,
    string Unit,
    double CurrentValue,
    bool IsWarningBreached,
    bool IsCriticalBreached);

public sealed record OperationalHealthReport(
    string OverallStatus,
    DateTime TimestampUtc,
    IReadOnlyList<ComponentHealthStatus> Components,
    IReadOnlyList<OperationalAlertThreshold> AlertThresholds,
    int TotalComponents,
    int HealthyComponents,
    int BreachedThresholdCount);
