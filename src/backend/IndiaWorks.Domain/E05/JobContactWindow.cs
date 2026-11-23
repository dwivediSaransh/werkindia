using System;

namespace IndiaWorks.Domain.E05;

/// <summary>
/// Candidate call/message contact window for a job posting.
/// Defines allowed channels and time windows for employer outreach.
/// </summary>
public sealed class JobContactWindow
{
    public Guid Id { get; private set; }
    public Guid JobPostingId { get; private set; }
    public TimeOnly? WindowStartTime { get; private set; }
    public TimeOnly? WindowEndTime { get; private set; }
    public bool IsCallAllowed { get; private set; }
    public bool IsWhatsappAllowed { get; private set; }
    public bool IsSmsAllowed { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    // Navigation
    public JobPosting? JobPosting { get; private set; }

    private JobContactWindow()
    {
    }

    public static JobContactWindow Create(
        Guid jobPostingId,
        TimeOnly? windowStartTime = null,
        TimeOnly? windowEndTime = null,
        bool isCallAllowed = false,
        bool isWhatsappAllowed = false,
        bool isSmsAllowed = false)
    {
        var now = DateTime.UtcNow;
        return new JobContactWindow
        {
            Id = Guid.NewGuid(),
            JobPostingId = jobPostingId,
            WindowStartTime = windowStartTime,
            WindowEndTime = windowEndTime,
            IsCallAllowed = isCallAllowed,
            IsWhatsappAllowed = isWhatsappAllowed,
            IsSmsAllowed = isSmsAllowed,
            CreatedAt = now,
            UpdatedAt = null
        };
    }

    public void Update(
        TimeOnly? windowStartTime,
        TimeOnly? windowEndTime,
        bool isCallAllowed,
        bool isWhatsappAllowed,
        bool isSmsAllowed)
    {
        WindowStartTime = windowStartTime;
        WindowEndTime = windowEndTime;
        IsCallAllowed = isCallAllowed;
        IsWhatsappAllowed = isWhatsappAllowed;
        IsSmsAllowed = isSmsAllowed;
        UpdatedAt = DateTime.UtcNow;
    }
}