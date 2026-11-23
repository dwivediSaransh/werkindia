using System;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Domain.E09;

/// <summary>
/// Represents an outbound notification delivery record for a single matched job posting.
/// Uses a unique composite dedupe key (Subscription + JobPosting + Channel + DeliveryWindowKey)
/// to strictly prevent duplicate notifications across runs.
/// </summary>
public sealed class JobAlertDelivery
{
    public Guid Id { get; private set; }
    public Guid JobAlertRunId { get; private set; }
    public Guid JobAlertSubscriptionId { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public Guid JobPostingId { get; private set; }
    public string Channel { get; private set; } = AlertChannel.Sms;
    public string DeliveryWindowKey { get; private set; } = null!;
    public string? ProviderMessageId { get; private set; }
    public string Status { get; private set; } = AlertDeliveryStatus.Queued;
    public DateTime QueuedAt { get; private set; }
    public DateTime? SentAt { get; private set; }
    public DateTime? DeliveredAt { get; private set; }
    public DateTime? OpenedAt { get; private set; }
    public DateTime? ClickedAt { get; private set; }
    public string? ErrorMessage { get; private set; }

    // Navigations
    public JobAlertRun? JobAlertRun { get; private set; }
    public JobAlertSubscription? JobAlertSubscription { get; private set; }
    public CandidateProfile? CandidateProfile { get; private set; }
    public JobPosting? JobPosting { get; private set; }

    private JobAlertDelivery() { }

    public static JobAlertDelivery Create(
        Guid jobAlertRunId,
        Guid jobAlertSubscriptionId,
        Guid candidateProfileId,
        Guid jobPostingId,
        string channel,
        string deliveryWindowKey,
        DateTime? queuedAt = null)
    {
        if (jobAlertRunId == Guid.Empty)
            throw new ArgumentException("JobAlertRunId cannot be empty.", nameof(jobAlertRunId));
        if (jobAlertSubscriptionId == Guid.Empty)
            throw new ArgumentException("JobAlertSubscriptionId cannot be empty.", nameof(jobAlertSubscriptionId));
        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId cannot be empty.", nameof(candidateProfileId));
        if (jobPostingId == Guid.Empty)
            throw new ArgumentException("JobPostingId cannot be empty.", nameof(jobPostingId));
        if (!AlertChannel.IsValid(channel))
            throw new ArgumentException($"Invalid alert channel: {channel}", nameof(channel));
        if (string.IsNullOrWhiteSpace(deliveryWindowKey))
            throw new ArgumentException("DeliveryWindowKey cannot be empty.", nameof(deliveryWindowKey));

        var now = queuedAt ?? DateTime.UtcNow;
        return new JobAlertDelivery
        {
            Id = Guid.NewGuid(),
            JobAlertRunId = jobAlertRunId,
            JobAlertSubscriptionId = jobAlertSubscriptionId,
            CandidateProfileId = candidateProfileId,
            JobPostingId = jobPostingId,
            Channel = channel.ToUpperInvariant(),
            DeliveryWindowKey = deliveryWindowKey,
            Status = AlertDeliveryStatus.Queued,
            QueuedAt = now
        };
    }

    public static string BuildDedupeKey(Guid jobPostingId, string channel, string windowPeriod)
    {
        return $"{jobPostingId:N}_{channel.ToUpperInvariant()}_{windowPeriod}";
    }

    public void MarkSent(string? providerMessageId = null, DateTime? sentAt = null)
    {
        Status = AlertDeliveryStatus.Sent;
        ProviderMessageId = providerMessageId ?? ProviderMessageId;
        SentAt = sentAt ?? DateTime.UtcNow;
        ErrorMessage = null;
    }

    public void MarkDelivered(DateTime? deliveredAt = null)
    {
        Status = AlertDeliveryStatus.Delivered;
        DeliveredAt = deliveredAt ?? DateTime.UtcNow;
    }

    public void MarkFailed(string errorMessage)
    {
        Status = AlertDeliveryStatus.Failed;
        ErrorMessage = string.IsNullOrWhiteSpace(errorMessage) ? "Delivery failed" : errorMessage;
    }

    public void MarkOpened(DateTime? openedAt = null)
    {
        Status = AlertDeliveryStatus.Opened;
        OpenedAt = openedAt ?? DateTime.UtcNow;
    }

    public void MarkClicked(DateTime? clickedAt = null)
    {
        Status = AlertDeliveryStatus.Clicked;
        ClickedAt = clickedAt ?? DateTime.UtcNow;
    }
}
