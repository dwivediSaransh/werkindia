using System;
using System.Collections.Generic;

namespace IndiaWorks.Domain.E09;

/// <summary>
/// Represents a single evaluation execution for a job alert subscription against newly published jobs.
/// Records the evaluated watermark window, match count, execution status, and any error encountered.
/// </summary>
public sealed class JobAlertRun
{
    public Guid Id { get; private set; }
    public Guid JobAlertSubscriptionId { get; private set; }
    public DateTime? WatermarkFrom { get; private set; }
    public DateTime WatermarkTo { get; private set; }
    public int MatchedCount { get; private set; }
    public string Status { get; private set; } = AlertRunStatus.Started;
    public DateTime StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public string? ErrorCode { get; private set; }

    // Navigations
    public JobAlertSubscription? JobAlertSubscription { get; private set; }
    public ICollection<JobAlertDelivery> Deliveries { get; private set; } = new List<JobAlertDelivery>();

    private JobAlertRun() { }

    public static JobAlertRun Start(
        Guid jobAlertSubscriptionId,
        DateTime? watermarkFrom,
        DateTime watermarkTo,
        DateTime? startedAt = null)
    {
        if (jobAlertSubscriptionId == Guid.Empty)
            throw new ArgumentException("JobAlertSubscriptionId cannot be empty.", nameof(jobAlertSubscriptionId));

        var now = startedAt ?? DateTime.UtcNow;
        return new JobAlertRun
        {
            Id = Guid.NewGuid(),
            JobAlertSubscriptionId = jobAlertSubscriptionId,
            WatermarkFrom = watermarkFrom,
            WatermarkTo = watermarkTo,
            MatchedCount = 0,
            Status = AlertRunStatus.Started,
            StartedAt = now
        };
    }

    public void Complete(int matchedCount, DateTime? completedAt = null)
    {
        MatchedCount = Math.Max(0, matchedCount);
        Status = AlertRunStatus.Completed;
        CompletedAt = completedAt ?? DateTime.UtcNow;
        ErrorCode = null;
    }

    public void Fail(string errorCode, DateTime? completedAt = null)
    {
        Status = AlertRunStatus.Failed;
        ErrorCode = string.IsNullOrWhiteSpace(errorCode) ? "UNKNOWN_ERROR" : errorCode;
        CompletedAt = completedAt ?? DateTime.UtcNow;
    }
}
