using System;
using System.Collections.Generic;
using System.Linq;
using IndiaWorks.Contracts.Health;

namespace IndiaWorks.Application.Features.E15.Implement;

/// <summary>
/// Operational health and readiness dashboard evaluator.
/// Monitors DB, GraphQL, workers, webhooks, alert notifications, and queue metrics
/// with defined warning and critical operational thresholds.
/// </summary>
public sealed class OperationalHealthDashboardService
{
    public static readonly IReadOnlyList<(string Metric, double Warning, double Critical, string Unit)> StandardThresholds =
        new List<(string, double, double, string)>
        {
            ("queue_depth", 500, 2000, "messages"),
            ("webhook_failure_rate", 2.0, 5.0, "percent"),
            ("db_pool_utilization", 80.0, 95.0, "percent"),
            ("graphql_p95_latency", 250.0, 1000.0, "ms")
        };

    public OperationalHealthReport Evaluate(
        IEnumerable<ComponentHealthStatus> componentStatuses,
        IReadOnlyDictionary<string, double>? currentMetrics = null)
    {
        var components = componentStatuses?.ToList() ?? new List<ComponentHealthStatus>();
        if (components.Count == 0)
        {
            throw new ArgumentException("Component status list cannot be null or empty.", nameof(componentStatuses));
        }

        var metrics = currentMetrics ?? new Dictionary<string, double>();
        var evaluatedThresholds = new List<OperationalAlertThreshold>();
        int breachedCount = 0;

        foreach (var rule in StandardThresholds)
        {
            metrics.TryGetValue(rule.Metric, out double val);
            bool isWarning = val >= rule.Warning;
            bool isCritical = val >= rule.Critical;

            if (isWarning || isCritical)
            {
                breachedCount++;
            }

            evaluatedThresholds.Add(new OperationalAlertThreshold(
                MetricName: rule.Metric,
                WarningThreshold: rule.Warning,
                CriticalThreshold: rule.Critical,
                Unit: rule.Unit,
                CurrentValue: val,
                IsWarningBreached: isWarning,
                IsCriticalBreached: isCritical));
        }

        int healthyCount = components.Count(c => c.Status == HealthStatusLevel.Healthy);
        bool anyUnhealthy = components.Any(c => c.Status == HealthStatusLevel.Unhealthy);
        bool anyCriticalBreached = evaluatedThresholds.Any(t => t.IsCriticalBreached);
        bool anyDegraded = components.Any(c => c.Status == HealthStatusLevel.Degraded);
        bool anyWarningBreached = evaluatedThresholds.Any(t => t.IsWarningBreached);

        string overallStatus;
        if (anyUnhealthy || anyCriticalBreached)
        {
            overallStatus = HealthStatusLevel.Unhealthy;
        }
        else if (anyDegraded || anyWarningBreached)
        {
            overallStatus = HealthStatusLevel.Degraded;
        }
        else
        {
            overallStatus = HealthStatusLevel.Healthy;
        }

        return new OperationalHealthReport(
            OverallStatus: overallStatus,
            TimestampUtc: DateTime.UtcNow,
            Components: components.AsReadOnly(),
            AlertThresholds: evaluatedThresholds.AsReadOnly(),
            TotalComponents: components.Count,
            HealthyComponents: healthyCount,
            BreachedThresholdCount: breachedCount);
    }
}
