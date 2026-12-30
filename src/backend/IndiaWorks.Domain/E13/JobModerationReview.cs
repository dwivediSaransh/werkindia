using System;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Domain.E13;

/// <summary>
/// Represents a moderation review for a job posting.
/// Tracks PENDING / APPROVED / REJECTED / SUSPENDED decisions
/// separate from the job lifecycle status.
/// One review per job posting; the same job cannot have two reviews.
/// </summary>
public sealed class JobModerationReview
{
    public Guid Id { get; private set; }
    public Guid JobPostingId { get; private set; }
    public ModerationStatus Status { get; private set; }
    public string? Reason { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    // Navigation
    public JobPosting? JobPosting { get; private set; }

    private JobModerationReview()
    {
    }

    public static JobModerationReview Create(Guid jobPostingId)
    {
        if (jobPostingId == Guid.Empty)
            throw new ArgumentException("A job posting is required for moderation.", nameof(jobPostingId));

        return new JobModerationReview
        {
            Id = Guid.NewGuid(),
            JobPostingId = jobPostingId,
            Status = ModerationStatus.Pending,
            Reason = null,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = null,
        };
    }

    public void Approve(string? reason = null)
    {
        if (Status == ModerationStatus.Approved)
            throw new InvalidOperationException($"Already {Status}.");
        if (Status != ModerationStatus.Pending)
            throw new InvalidOperationException($"Cannot approve from {Status} state.");

        Status = ModerationStatus.Approved;
        Reason = reason;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Reject(string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        if (Status == ModerationStatus.Rejected)
            throw new InvalidOperationException($"Already {Status}.");
        if (Status != ModerationStatus.Pending)
            throw new InvalidOperationException($"Cannot reject from {Status} state.");

        Status = ModerationStatus.Rejected;
        Reason = reason;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Suspend(string? reason = null)
    {
        if (Status == ModerationStatus.Suspended)
            throw new InvalidOperationException($"Already {Status}.");
        if (Status != ModerationStatus.Pending && Status != ModerationStatus.Approved)
            throw new InvalidOperationException($"Cannot suspend from {Status} state.");

        Status = ModerationStatus.Suspended;
        Reason = reason;
        UpdatedAt = DateTime.UtcNow;
    }
}
