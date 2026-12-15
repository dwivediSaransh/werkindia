using System;
using IndiaWorks.Domain.E03;

namespace IndiaWorks.Domain.E05;

/// <summary>
/// Interview window for a job posting.
/// Models interview type, time window, geography/address, instructions and address visibility.
/// </summary>
public sealed class JobInterviewWindow
{
    public Guid Id { get; private set; }
    public Guid JobPostingId { get; private set; }
    public InterviewType InterviewType { get; private set; }
    public DateOnly InterviewDate { get; private set; }
    public TimeOnly? WindowStartTime { get; private set; }
    public TimeOnly? WindowEndTime { get; private set; }

    public Guid? GeographyId { get; private set; }
    public Geography? Geography { get; private set; }

    public string? AddressLine1 { get; private set; }
    public string? AddressLine2 { get; private set; }
    public string? PostalCode { get; private set; }

    public string? Instructions { get; private set; }
    public AddressVisibility AddressVisibility { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    // Navigation
    public JobPosting? JobPosting { get; private set; }

    private JobInterviewWindow()
    {
    }

    public static JobInterviewWindow Create(
        Guid jobPostingId,
        InterviewType interviewType,
        DateOnly interviewDate,
        TimeOnly? windowStartTime = null,
        TimeOnly? windowEndTime = null,
        Guid? geographyId = null,
        string? addressLine1 = null,
        string? addressLine2 = null,
        string? postalCode = null,
        string? instructions = null,
        AddressVisibility addressVisibility = AddressVisibility.OrganisationOnly)
    {
        var now = DateTime.UtcNow;
        return new JobInterviewWindow
        {
            Id = Guid.NewGuid(),
            JobPostingId = jobPostingId,
            InterviewType = interviewType,
            InterviewDate = interviewDate,
            WindowStartTime = windowStartTime,
            WindowEndTime = windowEndTime,
            GeographyId = geographyId,
            AddressLine1 = string.IsNullOrWhiteSpace(addressLine1) ? null : addressLine1.Trim(),
            AddressLine2 = string.IsNullOrWhiteSpace(addressLine2) ? null : addressLine2.Trim(),
            PostalCode = string.IsNullOrWhiteSpace(postalCode) ? null : postalCode.Trim(),
            Instructions = string.IsNullOrWhiteSpace(instructions) ? null : instructions.Trim(),
            AddressVisibility = addressVisibility,
            CreatedAt = now,
            UpdatedAt = null
        };
    }

    public void Update(
        InterviewType interviewType,
        DateOnly interviewDate,
        TimeOnly? windowStartTime,
        TimeOnly? windowEndTime,
        Guid? geographyId,
        string? addressLine1,
        string? addressLine2,
        string? postalCode,
        string? instructions,
        AddressVisibility addressVisibility)
    {
        InterviewType = interviewType;
        InterviewDate = interviewDate;
        WindowStartTime = windowStartTime;
        WindowEndTime = windowEndTime;
        GeographyId = geographyId;
        AddressLine1 = string.IsNullOrWhiteSpace(addressLine1) ? null : addressLine1.Trim();
        AddressLine2 = string.IsNullOrWhiteSpace(addressLine2) ? null : addressLine2.Trim();
        PostalCode = string.IsNullOrWhiteSpace(postalCode) ? null : postalCode.Trim();
        Instructions = string.IsNullOrWhiteSpace(instructions) ? null : instructions.Trim();
        AddressVisibility = addressVisibility;
        UpdatedAt = DateTime.UtcNow;
    }
}