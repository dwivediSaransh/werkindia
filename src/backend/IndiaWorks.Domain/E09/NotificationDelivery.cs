using System;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Domain.E09;

/// <summary>
/// Represents a notification delivery record with a generic lifecycle: SENT, DELIVERED, FAILED, OPENED, CLICKED.
/// </summary>
public sealed class NotificationDelivery
{
    public const int MaxChannelLength = 20;
    public const int MaxStatusLength = 20;
    public const int MaxProviderMessageIdLength = 150;
    public const int MaxErrorMessageLength = 500;

    public Guid Id { get; private set; }
    public Guid NotificationPreferenceId { get; private set; }
    public NotificationPreference? NotificationPreference { get; private set; }

    public string Channel { get; private set; } = string.Empty;
    public string Status { get; private set; } = string.Empty;
    public string? ProviderMessageId { get; private set; }
    public DateTime? SentAt { get; private set; }
    public DateTime? DeliveredAt { get; private set; }
    public DateTime? OpenedAt { get; private set; }
    public DateTime? ClickedAt { get; private set; }
    public string? ErrorMessage { get; private set; }

    public DateTime CreatedAt { get; private set; }

    private NotificationDelivery() { }

    /// <summary>
    /// Creates a new notification delivery record.
    /// </summary>
    /// <param name="notificationPreferenceId">The notification preference identifier.</param>
    /// <param name="channel">The channel used for this delivery (e.g., email, sms, in-app, push).</param>
    /// <param name="status">The initial status (typically Queued or SENT).</param>
    /// <param name="providerMessageId">Optional provider message identifier.</param>
    /// <param name="createdAt">Optional creation timestamp (defaults to now).</param>
    public static NotificationDelivery Create(
        Guid notificationPreferenceId,
        string channel,
        string status,
        string? providerMessageId = null,
        DateTime? createdAt = null)
    {
        if (notificationPreferenceId == Guid.Empty)
            throw new ArgumentException("NotificationPreferenceId must not be empty.", nameof(notificationPreferenceId));

        if (string.IsNullOrWhiteSpace(channel))
            throw new ArgumentException("Channel must not be empty.", nameof(channel));

        if (channel.Length > MaxChannelLength)
            throw new ArgumentOutOfRangeException(nameof(channel), $"Channel must be at most {MaxChannelLength} characters.");

        if (string.IsNullOrWhiteSpace(status))
            throw new ArgumentException("Status must not be empty.", nameof(status));

        if (status.Length > MaxStatusLength)
            throw new ArgumentOutOfRangeException(nameof(status), $"Status must be at most {MaxStatusLength} characters.");

        if (!string.IsNullOrWhiteSpace(providerMessageId) && providerMessageId.Length > MaxProviderMessageIdLength)
            throw new ArgumentOutOfRangeException(nameof(providerMessageId), $"ProviderMessageId must be at most {MaxProviderMessageIdLength} characters.");

        return new NotificationDelivery
        {
            Id = Guid.NewGuid(),
            NotificationPreferenceId = notificationPreferenceId,
            Channel = channel.Trim().ToLowerInvariant(),
            Status = status.Trim(),
            ProviderMessageId = string.IsNullOrWhiteSpace(providerMessageId) ? null : providerMessageId.Trim(),
            SentAt = null,
            DeliveredAt = null,
            OpenedAt = null,
            ClickedAt = null,
            ErrorMessage = null,
            CreatedAt = createdAt ?? DateTime.UtcNow
        };
    }

    /// <summary>
    /// Marks the delivery as sent.
    /// </summary>
    /// <param name="providerMessageId">Optional provider message identifier.</param>
    /// <param name="sentAt">Optional sent timestamp (defaults to now).</param>
    public void MarkSent(string? providerMessageId = null, DateTime? sentAt = null)
    {
        Status = "SENT";
        ProviderMessageId = string.IsNullOrWhiteSpace(providerMessageId) ? ProviderMessageId : providerMessageId.Trim();
        SentAt = sentAt ?? DateTime.UtcNow;
        ErrorMessage = null;
    }

    /// <summary>
    /// Marks the delivery as delivered.
    /// </summary>
    /// <param name="deliveredAt">Optional delivered timestamp (defaults to now).</param>
    public void MarkDelivered(DateTime? deliveredAt = null)
    {
        Status = "DELIVERED";
        DeliveredAt = deliveredAt ?? DateTime.UtcNow;
        ErrorMessage = null;
    }

    /// <summary>
    /// Marks the delivery as failed.
    /// </summary>
    /// <param name="errorMessage">The error message.</param>
    public void MarkFailed(string errorMessage)
    {
        Status = "FAILED";
        ErrorMessage = string.IsNullOrWhiteSpace(errorMessage) ? "Delivery failed" : errorMessage.Trim();
        ErrorMessage = ErrorMessage?.Length > MaxErrorMessageLength 
            ? ErrorMessage.Substring(0, MaxErrorMessageLength) 
            : ErrorMessage;
    }

    /// <summary>
    /// Marks the delivery as opened.
    /// </summary>
    /// <param name="openedAt">Optional opened timestamp (defaults to now).</param>
    public void MarkOpened(DateTime? openedAt = null)
    {
        Status = "OPENED";
        OpenedAt = openedAt ?? DateTime.UtcNow;
        ErrorMessage = null;
    }

    /// <summary>
    /// Marks the delivery as clicked.
    /// </summary>
    /// <param name="clickedAt">Optional clicked timestamp (defaults to now).</param>
    public void MarkClicked(DateTime? clickedAt = null)
    {
        Status = "CLICKED";
        ClickedAt = clickedAt ?? DateTime.UtcNow;
        ErrorMessage = null;
    }
}