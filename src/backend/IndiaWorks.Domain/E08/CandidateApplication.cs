using System;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Domain.E08;

/// <summary>
/// Represents a job application submitted by a candidate.
/// Invariant: Unique application per (CandidateProfileId, JobPostingId).
/// Tracks status progression, source channel, and audit timestamps.
/// </summary>
public sealed class CandidateApplication
{
    public Guid Id { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public Guid JobPostingId { get; private set; }
    public ApplicationStatus Status { get; private set; }
    public ApplicationSource Source { get; private set; }
    public DateTime AppliedAt { get; private set; }
    public DateTime LastStatusAt { get; private set; }
    public DateTime? WithdrawnAt { get; private set; }
    public long? CandidateProfileVersion { get; private set; }
    public byte[]? JobPostingVersion { get; private set; }

    // Navigations
    public CandidateProfile? CandidateProfile { get; private set; }
    public JobPosting? JobPosting { get; private set; }

    private CandidateApplication() { }

    public static CandidateApplication Create(
        Guid candidateProfileId,
        Guid jobPostingId,
        ApplicationSource source = ApplicationSource.JobFeed,
        long? profileVersion = null,
        byte[]? jobVersion = null,
        DateTime? appliedAt = null)
    {
        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId cannot be empty.", nameof(candidateProfileId));
        if (jobPostingId == Guid.Empty)
            throw new ArgumentException("JobPostingId cannot be empty.", nameof(jobPostingId));

        var now = appliedAt ?? DateTime.UtcNow;

        return new CandidateApplication
        {
            Id = Guid.NewGuid(),
            CandidateProfileId = candidateProfileId,
            JobPostingId = jobPostingId,
            Status = ApplicationStatus.Applied,
            Source = source,
            AppliedAt = now,
            LastStatusAt = now,
            CandidateProfileVersion = profileVersion,
            JobPostingVersion = jobVersion
        };
    }

    public void UpdateStatus(ApplicationStatus newStatus, DateTime? statusAt = null)
    {
        Status = newStatus;
        LastStatusAt = statusAt ?? DateTime.UtcNow;

        if (newStatus == ApplicationStatus.Withdrawn)
        {
            WithdrawnAt = LastStatusAt;
        }
    }

    public void Withdraw(DateTime? withdrawnAt = null)
    {
        UpdateStatus(ApplicationStatus.Withdrawn, withdrawnAt);
    }
}
