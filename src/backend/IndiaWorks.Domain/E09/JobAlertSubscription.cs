using System;
using System.Collections.Generic;
using System.Globalization;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Domain.E09;

/// <summary>
/// Candidate job alert subscription for receiving notifications matching a saved job search or filter.
/// Tracks channel, frequency, timezone, quiet hours, evaluation watermark, and consecutive failures.
/// </summary>
public sealed class JobAlertSubscription
{
    public Guid Id { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public Guid? SavedJobSearchId { get; private set; }
    public string? Name { get; private set; }
    public string FilterJson { get; private set; } = null!;
    public string Channel { get; private set; } = AlertChannel.Sms;
    public string Frequency { get; private set; } = AlertFrequency.Instant;
    public bool IsActive { get; private set; }
    public string Timezone { get; private set; } = "Asia/Kolkata";
    public string? QuietHoursStart { get; private set; }
    public string? QuietHoursEnd { get; private set; }
    public DateTime? Watermark { get; private set; }
    public DateTime? LastDeliveredAt { get; private set; }
    public int ConsecutiveFailureCount { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    // Navigations
    public CandidateProfile? CandidateProfile { get; private set; }
    public SavedJobSearch? SavedJobSearch { get; private set; }
    public ICollection<JobAlertRun> Runs { get; private set; } = new List<JobAlertRun>();
    public ICollection<JobAlertDelivery> Deliveries { get; private set; } = new List<JobAlertDelivery>();

    private JobAlertSubscription() { }

    public static JobAlertSubscription Create(
        Guid candidateProfileId,
        string filterJson,
        Guid? savedJobSearchId = null,
        string? name = null,
        string channel = AlertChannel.Sms,
        string frequency = AlertFrequency.Instant,
        string timezone = "Asia/Kolkata",
        string? quietHoursStart = null,
        string? quietHoursEnd = null,
        DateTime? createdAt = null)
    {
        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId cannot be empty.", nameof(candidateProfileId));
        if (string.IsNullOrWhiteSpace(filterJson))
            throw new ArgumentException("FilterJson cannot be empty.", nameof(filterJson));
        if (!AlertChannel.IsValid(channel))
            throw new ArgumentException($"Invalid alert channel: {channel}", nameof(channel));
        if (!AlertFrequency.IsValid(frequency))
            throw new ArgumentException($"Invalid alert frequency: {frequency}", nameof(frequency));

        ValidateQuietHours(quietHoursStart, quietHoursEnd);

        var now = createdAt ?? DateTime.UtcNow;
        return new JobAlertSubscription
        {
            Id = Guid.NewGuid(),
            CandidateProfileId = candidateProfileId,
            SavedJobSearchId = savedJobSearchId,
            Name = name,
            FilterJson = filterJson,
            Channel = channel.ToUpperInvariant(),
            Frequency = frequency.ToUpperInvariant(),
            IsActive = true,
            Timezone = string.IsNullOrWhiteSpace(timezone) ? "Asia/Kolkata" : timezone,
            QuietHoursStart = quietHoursStart,
            QuietHoursEnd = quietHoursEnd,
            Watermark = now,
            ConsecutiveFailureCount = 0,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void UpdatePreferences(
        string channel,
        string frequency,
        string? timezone,
        string? quietHoursStart,
        string? quietHoursEnd,
        string? name = null)
    {
        if (!AlertChannel.IsValid(channel))
            throw new ArgumentException($"Invalid alert channel: {channel}", nameof(channel));
        if (!AlertFrequency.IsValid(frequency))
            throw new ArgumentException($"Invalid alert frequency: {frequency}", nameof(frequency));

        ValidateQuietHours(quietHoursStart, quietHoursEnd);

        Channel = channel.ToUpperInvariant();
        Frequency = frequency.ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(timezone))
            Timezone = timezone;
        QuietHoursStart = quietHoursStart;
        QuietHoursEnd = quietHoursEnd;
        if (name != null)
            Name = name;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateFilter(string filterJson, Guid? savedJobSearchId = null)
    {
        if (string.IsNullOrWhiteSpace(filterJson))
            throw new ArgumentException("FilterJson cannot be empty.", nameof(filterJson));

        FilterJson = filterJson;
        if (savedJobSearchId.HasValue)
            SavedJobSearchId = savedJobSearchId;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Pause()
    {
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Resume()
    {
        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AdvanceWatermark(DateTime newWatermark)
    {
        if (Watermark == null || newWatermark > Watermark.Value)
        {
            Watermark = newWatermark;
            UpdatedAt = DateTime.UtcNow;
        }
    }

    public void RecordDeliverySuccess(DateTime deliveredAt)
    {
        LastDeliveredAt = deliveredAt;
        ConsecutiveFailureCount = 0;
        UpdatedAt = DateTime.UtcNow;
    }

    public void RecordDeliveryFailure()
    {
        ConsecutiveFailureCount++;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Checks whether the specified UTC instant falls inside the subscription's configured quiet hours.
    /// </summary>
    public bool IsInQuietHours(DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(QuietHoursStart) || string.IsNullOrWhiteSpace(QuietHoursEnd))
            return false;

        if (!TimeSpan.TryParseExact(QuietHoursStart, @"h\:mm", CultureInfo.InvariantCulture, out var start) &&
            !TimeSpan.TryParseExact(QuietHoursStart, @"hh\:mm", CultureInfo.InvariantCulture, out start))
            return false;

        if (!TimeSpan.TryParseExact(QuietHoursEnd, @"h\:mm", CultureInfo.InvariantCulture, out var end) &&
            !TimeSpan.TryParseExact(QuietHoursEnd, @"hh\:mm", CultureInfo.InvariantCulture, out end))
            return false;

        DateTime localTime;
        try
        {
            var tzInfo = TimeZoneInfo.FindSystemTimeZoneById(Timezone);
            localTime = TimeZoneInfo.ConvertTimeFromUtc(utcNow, tzInfo);
        }
        catch (TimeZoneNotFoundException)
        {
            // Fallback for Asia/Kolkata / India Standard Time (+05:30)
            localTime = utcNow.AddHours(5.5);
        }
        catch (Exception)
        {
            localTime = utcNow.AddHours(5.5);
        }

        var timeOfDay = localTime.TimeOfDay;

        if (start < end)
        {
            // Simple interval within the same day (e.g. 13:00 to 15:00)
            return timeOfDay >= start && timeOfDay < end;
        }
        else
        {
            // Overnight interval (e.g. 22:00 to 08:00)
            return timeOfDay >= start || timeOfDay < end;
        }
    }

    private static void ValidateQuietHours(string? start, string? end)
    {
        if (string.IsNullOrWhiteSpace(start) && string.IsNullOrWhiteSpace(end))
            return;

        if (string.IsNullOrWhiteSpace(start) || string.IsNullOrWhiteSpace(end))
            throw new ArgumentException("Both quiet hours start and end must be specified together.");

        if (!TimeSpan.TryParseExact(start, @"h\:mm", CultureInfo.InvariantCulture, out _) &&
            !TimeSpan.TryParseExact(start, @"hh\:mm", CultureInfo.InvariantCulture, out _))
            throw new ArgumentException($"Quiet hours start must be in HH:mm format, got: {start}");

        if (!TimeSpan.TryParseExact(end, @"h\:mm", CultureInfo.InvariantCulture, out _) &&
            !TimeSpan.TryParseExact(end, @"hh\:mm", CultureInfo.InvariantCulture, out _))
            throw new ArgumentException($"Quiet hours end must be in HH:mm format, got: {end}");
    }
}
