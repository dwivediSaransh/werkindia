using System;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Domain.E09;

/// <summary>
/// Represents a candidate's notification preference for a specific purpose and channel.
/// </summary>
public sealed class NotificationPreference
{
    public const int MaxPurposeLength = 100;
    public const int MaxChannelLength = 20;

    public Guid Id { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public CandidateProfile? CandidateProfile { get; private set; }

    public string Purpose { get; private set; } = string.Empty;
    public string Channel { get; private set; } = string.Empty;
    public bool IsOptIn { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private NotificationPreference() { }

    /// <summary>
    /// Creates a new notification preference record.
    /// </summary>
    /// <param name="candidateProfileId">The candidate profile identifier.</param>
    /// <param name="purpose">The purpose of the notification (e.g., job alert, promotion).</param>
    /// <param name="channel">The channel (e.g., email, sms, in-app, push).</param>
    /// <param name="isOptIn">Whether the candidate has opted in.</param>
    public static NotificationPreference Create(
        Guid candidateProfileId,
        string purpose,
        string channel,
        bool isOptIn)
    {
        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId must not be empty.", nameof(candidateProfileId));

        if (string.IsNullOrWhiteSpace(purpose))
            throw new ArgumentException("Purpose must not be empty.", nameof(purpose));

        if (purpose.Length > MaxPurposeLength)
            throw new ArgumentOutOfRangeException(nameof(purpose), $"Purpose must be at most {MaxPurposeLength} characters.");

        if (string.IsNullOrWhiteSpace(channel))
            throw new ArgumentException("Channel must not be empty.", nameof(channel));

        if (channel.Length > MaxChannelLength)
            throw new ArgumentOutOfRangeException(nameof(channel), $"Channel must be at most {MaxChannelLength} characters.");

        // Validate channel against known values? We'll allow any channel for now, but we can restrict later.
        // For now, we'll just accept any non-empty string.

        return new NotificationPreference
        {
            Id = Guid.NewGuid(),
            CandidateProfileId = candidateProfileId,
            Purpose = purpose.Trim(),
            Channel = channel.Trim().ToLowerInvariant(),
            IsOptIn = isOptIn,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null
        };
    }

    /// <summary>
    /// Updates the opt-in status.
    /// </summary>
    /// <param name="isOptIn">The new opt-in status.</param>
    public void UpdateOptIn(bool isOptIn)
    {
        IsOptIn = isOptIn;
        Touch();
    }

    /// <summary>
    /// Updates the purpose and/or channel.
    /// </summary>
    /// <param name="purpose">The new purpose.</param>
    /// <param name="channel">The new channel.</param>
    public void UpdatePurposeAndChannel(string purpose, string channel)
    {
        if (string.IsNullOrWhiteSpace(purpose))
            throw new ArgumentException("Purpose must not be empty.", nameof(purpose));

        if (purpose.Length > MaxPurposeLength)
            throw new ArgumentOutOfRangeException(nameof(purpose), $"Purpose must be at most {MaxPurposeLength} characters.");

        if (string.IsNullOrWhiteSpace(channel))
            throw new ArgumentException("Channel must not be empty.", nameof(channel));

        if (channel.Length > MaxChannelLength)
            throw new ArgumentOutOfRangeException(nameof(channel), $"Channel must be at most {MaxChannelLength} characters.");

        Purpose = purpose.Trim();
        Channel = channel.Trim().ToLowerInvariant();
        Touch();
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}