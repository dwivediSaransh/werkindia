using System;
using System.Collections.Generic;
using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E08;

namespace IndiaWorks.Domain.E10;

public static class InterviewType
{
    public const string WalkIn = "WALK_IN";
    public const string Phone = "PHONE";
    public const string Video = "VIDEO";
    public const string InPerson = "IN_PERSON";
    public const string Scheduled = "SCHEDULED";

    private static readonly HashSet<string> All = new(StringComparer.OrdinalIgnoreCase)
    {
        WalkIn, Phone, Video, InPerson, Scheduled
    };

    public static bool IsValid(string? type) => !string.IsNullOrWhiteSpace(type) && All.Contains(type);
}

public static class InterviewStatus
{
    public const string Scheduled = "SCHEDULED";
    public const string Completed = "COMPLETED";
    public const string Cancelled = "CANCELLED";
    public const string NoShow = "NO_SHOW";
    public const string Rescheduled = "RESCHEDULED";

    private static readonly HashSet<string> All = new(StringComparer.OrdinalIgnoreCase)
    {
        Scheduled, Completed, Cancelled, NoShow, Rescheduled
    };

    public static bool IsValid(string? status) => !string.IsNullOrWhiteSpace(status) && All.Contains(status);
}

/// <summary>
/// Application-linked interview entity tracking scheduled time, interview type, location, status, and outcome.
/// Belongs to an organisation and candidate application with audit trail.
/// </summary>
public sealed class Interview
{
    public const int MaxInterviewTypeLength = 20;
    public const int MaxStatusLength = 20;
    public const int MaxTimeZoneIdLength = 80;
    public const int MaxLocationTextLength = 500;
    public const int MaxOutcomeLength = 50;
    public const int MaxNotesLength = 2000;

    public Guid Id { get; private set; }
    public Guid CandidateApplicationId { get; private set; }
    public Guid OrganisationId { get; private set; }
    public Guid ScheduledByUserAccountId { get; private set; }
    public string InterviewType { get; private set; } = string.Empty;
    public DateTime ScheduledStartAt { get; private set; }
    public DateTime? ScheduledEndAt { get; private set; }
    public string? TimeZoneId { get; private set; }
    public string? LocationText { get; private set; }
    public byte[]? MeetingUrlEncrypted { get; private set; }
    public string Status { get; private set; } = E10.InterviewStatus.Scheduled;
    public string? Outcome { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    // Navigations
    public CandidateApplication? CandidateApplication { get; private set; }
    public Organisation? Organisation { get; private set; }
    public UserAccount? ScheduledByUserAccount { get; private set; }

    private Interview() { }

    public static Interview Create(
        Guid candidateApplicationId,
        Guid organisationId,
        Guid scheduledByUserAccountId,
        string interviewType,
        DateTime scheduledStartAt,
        DateTime? scheduledEndAt = null,
        string? timeZoneId = null,
        string? locationText = null,
        byte[]? meetingUrlEncrypted = null,
        string? notes = null,
        DateTime? createdAt = null)
    {
        if (candidateApplicationId == Guid.Empty)
            throw new ArgumentException("CandidateApplicationId cannot be empty.", nameof(candidateApplicationId));
        if (organisationId == Guid.Empty)
            throw new ArgumentException("OrganisationId cannot be empty.", nameof(organisationId));
        if (scheduledByUserAccountId == Guid.Empty)
            throw new ArgumentException("ScheduledByUserAccountId cannot be empty.", nameof(scheduledByUserAccountId));

        if (string.IsNullOrWhiteSpace(interviewType))
            throw new ArgumentException("InterviewType cannot be empty.", nameof(interviewType));

        var normalizedType = interviewType.Trim().ToUpperInvariant();
        if (!E10.InterviewType.IsValid(normalizedType))
            throw new ArgumentException($"Invalid interview type: '{interviewType}'.", nameof(interviewType));

        if (scheduledStartAt == default)
            throw new ArgumentException("ScheduledStartAt must be a valid date/time.", nameof(scheduledStartAt));

        if (scheduledEndAt.HasValue && scheduledEndAt.Value < scheduledStartAt)
            throw new ArgumentException("ScheduledEndAt cannot be earlier than ScheduledStartAt.", nameof(scheduledEndAt));

        if (locationText?.Length > MaxLocationTextLength)
            throw new ArgumentException($"LocationText cannot exceed {MaxLocationTextLength} characters.", nameof(locationText));

        if (notes?.Length > MaxNotesLength)
            throw new ArgumentException($"Notes cannot exceed {MaxNotesLength} characters.", nameof(notes));

        if (timeZoneId?.Length > MaxTimeZoneIdLength)
            throw new ArgumentException($"TimeZoneId cannot exceed {MaxTimeZoneIdLength} characters.", nameof(timeZoneId));

        var now = createdAt ?? DateTime.UtcNow;

        return new Interview
        {
            Id = Guid.NewGuid(),
            CandidateApplicationId = candidateApplicationId,
            OrganisationId = organisationId,
            ScheduledByUserAccountId = scheduledByUserAccountId,
            InterviewType = normalizedType,
            ScheduledStartAt = scheduledStartAt,
            ScheduledEndAt = scheduledEndAt,
            TimeZoneId = string.IsNullOrWhiteSpace(timeZoneId) ? null : timeZoneId.Trim(),
            LocationText = string.IsNullOrWhiteSpace(locationText) ? null : locationText.Trim(),
            MeetingUrlEncrypted = meetingUrlEncrypted,
            Status = E10.InterviewStatus.Scheduled,
            Outcome = null,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            CreatedAt = now,
            UpdatedAt = null
        };
    }

    public void Reschedule(
        DateTime newStartAt,
        DateTime? newEndAt = null,
        string? newTimeZoneId = null,
        string? newLocationText = null,
        string? notes = null,
        DateTime? updatedAt = null)
    {
        if (Status == E10.InterviewStatus.Cancelled)
            throw new InvalidOperationException("Cannot reschedule a cancelled interview.");
        if (Status == E10.InterviewStatus.Completed)
            throw new InvalidOperationException("Cannot reschedule a completed interview.");

        if (newStartAt == default)
            throw new ArgumentException("ScheduledStartAt must be a valid date/time.", nameof(newStartAt));

        if (newEndAt.HasValue && newEndAt.Value < newStartAt)
            throw new ArgumentException("ScheduledEndAt cannot be earlier than ScheduledStartAt.", nameof(newEndAt));

        if (newLocationText?.Length > MaxLocationTextLength)
            throw new ArgumentException($"LocationText cannot exceed {MaxLocationTextLength} characters.", nameof(newLocationText));

        if (notes?.Length > MaxNotesLength)
            throw new ArgumentException($"Notes cannot exceed {MaxNotesLength} characters.", nameof(notes));

        if (newTimeZoneId?.Length > MaxTimeZoneIdLength)
            throw new ArgumentException($"TimeZoneId cannot exceed {MaxTimeZoneIdLength} characters.", nameof(newTimeZoneId));

        ScheduledStartAt = newStartAt;
        ScheduledEndAt = newEndAt;
        if (!string.IsNullOrWhiteSpace(newTimeZoneId))
            TimeZoneId = newTimeZoneId.Trim();
        if (newLocationText != null)
            LocationText = string.IsNullOrWhiteSpace(newLocationText) ? null : newLocationText.Trim();
        if (notes != null)
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

        Status = E10.InterviewStatus.Rescheduled;
        UpdatedAt = updatedAt ?? DateTime.UtcNow;
    }

    public void Cancel(string? reason = null, DateTime? updatedAt = null)
    {
        if (Status == E10.InterviewStatus.Cancelled)
            return;
        if (Status == E10.InterviewStatus.Completed)
            throw new InvalidOperationException("Cannot cancel an already completed interview.");

        Status = E10.InterviewStatus.Cancelled;
        if (!string.IsNullOrWhiteSpace(reason))
        {
            Notes = string.IsNullOrWhiteSpace(Notes)
                ? $"Cancelled: {reason.Trim()}"
                : $"{Notes}\nCancelled: {reason.Trim()}";
        }
        UpdatedAt = updatedAt ?? DateTime.UtcNow;
    }

    public void Complete(string? outcome = null, string? notes = null, DateTime? updatedAt = null)
    {
        if (Status == E10.InterviewStatus.Cancelled)
            throw new InvalidOperationException("Cannot complete a cancelled interview.");

        if (outcome?.Length > MaxOutcomeLength)
            throw new ArgumentException($"Outcome cannot exceed {MaxOutcomeLength} characters.", nameof(outcome));

        Status = E10.InterviewStatus.Completed;
        if (!string.IsNullOrWhiteSpace(outcome))
            Outcome = outcome.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(notes))
        {
            Notes = string.IsNullOrWhiteSpace(Notes)
                ? notes.Trim()
                : $"{Notes}\n{notes.Trim()}";
        }
        UpdatedAt = updatedAt ?? DateTime.UtcNow;
    }

    public void MarkNoShow(string? notes = null, DateTime? updatedAt = null)
    {
        if (Status == E10.InterviewStatus.Cancelled)
            throw new InvalidOperationException("Cannot mark a cancelled interview as no-show.");
        if (Status == E10.InterviewStatus.Completed)
            throw new InvalidOperationException("Cannot mark a completed interview as no-show.");

        Status = E10.InterviewStatus.NoShow;
        Outcome = "NO_SHOW";
        if (!string.IsNullOrWhiteSpace(notes))
        {
            Notes = string.IsNullOrWhiteSpace(Notes)
                ? notes.Trim()
                : $"{Notes}\n{notes.Trim()}";
        }
        UpdatedAt = updatedAt ?? DateTime.UtcNow;
    }

    public void UpdateOutcome(string outcome, string? notes = null, DateTime? updatedAt = null)
    {
        if (string.IsNullOrWhiteSpace(outcome))
            throw new ArgumentException("Outcome cannot be empty.", nameof(outcome));
        if (outcome.Length > MaxOutcomeLength)
            throw new ArgumentException($"Outcome cannot exceed {MaxOutcomeLength} characters.", nameof(outcome));

        Outcome = outcome.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(notes))
        {
            Notes = string.IsNullOrWhiteSpace(Notes)
                ? notes.Trim()
                : $"{Notes}\n{notes.Trim()}";
        }
        UpdatedAt = updatedAt ?? DateTime.UtcNow;
    }
}
