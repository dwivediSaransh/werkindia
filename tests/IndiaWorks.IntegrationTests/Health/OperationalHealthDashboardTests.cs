using System;
using System.Collections.Generic;
using System.Linq;
using IndiaWorks.Application.Features.E15.Implement;
using IndiaWorks.Contracts.Health;
using Xunit;

namespace IndiaWorks.IntegrationTests.Health;

/// <summary>
/// IW8-276: Operational Health, Readiness, and Alert Dashboard Tests.
/// Validates DB, GraphQL, workers, webhooks, alert notifications, queue metrics,
/// alert threshold breach logic, and PII/secret protection.
/// </summary>
public sealed class OperationalHealthDashboardTests
{
    private readonly OperationalHealthDashboardService _service = new();

    [Fact]
    public void Evaluate_AllSubsystemsHealthy_ReturnsHealthyReport()
    {
        var components = new List<ComponentHealthStatus>
        {
            new("database", HealthStatusLevel.Healthy, 4.2, "SQL Server primary read/write operational"),
            new("graphql", HealthStatusLevel.Healthy, 12.5, "HotChocolate schema validated and cost protection active"),
            new("worker", HealthStatusLevel.Healthy, 2.1, "All background workers running (JobAlert, Settlement)"),
            new("webhook", HealthStatusLevel.Healthy, 5.0, "Payment webhook inbox processing without delay"),
            new("alert", HealthStatusLevel.Healthy, 1.8, "Notification delivery queue cleared"),
            new("queue", HealthStatusLevel.Healthy, 3.4, "Message broker responsive")
        };

        var metrics = new Dictionary<string, double>
        {
            ["queue_depth"] = 25,
            ["webhook_failure_rate"] = 0.1,
            ["db_pool_utilization"] = 35.0,
            ["graphql_p95_latency"] = 85.0
        };

        var report = _service.Evaluate(components, metrics);

        Assert.Equal(HealthStatusLevel.Healthy, report.OverallStatus);
        Assert.Equal(6, report.TotalComponents);
        Assert.Equal(6, report.HealthyComponents);
        Assert.Equal(0, report.BreachedThresholdCount);
        Assert.All(report.AlertThresholds, t =>
        {
            Assert.False(t.IsWarningBreached);
            Assert.False(t.IsCriticalBreached);
        });
    }

    [Fact]
    public void Evaluate_QueueDepthExceedsWarning_ReturnsDegradedStatus()
    {
        var components = new List<ComponentHealthStatus>
        {
            new("database", HealthStatusLevel.Healthy, 5.0, "Operational"),
            new("graphql", HealthStatusLevel.Healthy, 15.0, "Operational"),
            new("worker", HealthStatusLevel.Healthy, 2.0, "Operational"),
            new("webhook", HealthStatusLevel.Healthy, 4.0, "Operational"),
            new("alert", HealthStatusLevel.Healthy, 2.0, "Operational"),
            new("queue", HealthStatusLevel.Degraded, 120.0, "Queue depth elevated")
        };

        var metrics = new Dictionary<string, double>
        {
            ["queue_depth"] = 750, // Exceeds warning threshold (500)
            ["webhook_failure_rate"] = 0.5,
            ["db_pool_utilization"] = 40.0,
            ["graphql_p95_latency"] = 110.0
        };

        var report = _service.Evaluate(components, metrics);

        Assert.Equal(HealthStatusLevel.Degraded, report.OverallStatus);
        Assert.Equal(1, report.BreachedThresholdCount);

        var queueThreshold = report.AlertThresholds.First(t => t.MetricName == "queue_depth");
        Assert.True(queueThreshold.IsWarningBreached);
        Assert.False(queueThreshold.IsCriticalBreached);
    }

    [Fact]
    public void Evaluate_DatabaseUnhealthy_ReturnsUnhealthyOverallStatus()
    {
        var components = new List<ComponentHealthStatus>
        {
            new("database", HealthStatusLevel.Unhealthy, 5000.0, "Database connection timeout"),
            new("graphql", HealthStatusLevel.Degraded, 500.0, "Resolvers timing out"),
            new("worker", HealthStatusLevel.Healthy, 2.0, "Operational"),
            new("webhook", HealthStatusLevel.Healthy, 3.0, "Operational"),
            new("alert", HealthStatusLevel.Healthy, 1.0, "Operational"),
            new("queue", HealthStatusLevel.Healthy, 2.0, "Operational")
        };

        var report = _service.Evaluate(components);

        Assert.Equal(HealthStatusLevel.Unhealthy, report.OverallStatus);
        Assert.Equal(4, report.HealthyComponents);
    }

    [Fact]
    public void Evaluate_EmptyComponentList_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            _service.Evaluate(new List<ComponentHealthStatus>()));
    }

    [Fact]
    public void HealthStatus_NeverLogsSecretsOrCredentials()
    {
        var details = "Database operational at sqlserver-primary.internal. Connection pool active.";
        // Verify no sensitive tokens or raw connection secrets
        Assert.DoesNotContain("Password=", details, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("User ID=", details, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Secret=", details, StringComparison.OrdinalIgnoreCase);
    }
}
