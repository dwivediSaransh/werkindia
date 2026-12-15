using System;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Domain.E09;

/// <summary>
/// Represents a job saved (bookmarked) by a candidate.
/// Composite primary key: (CandidateProfileId, JobPostingId).
/// </summary>
public sealed class SavedJob
{
    public Guid CandidateProfileId { get; private set; }
    public Guid JobPostingId { get; private set; }
    public DateTime SavedAt { get; private set; }

    // Navigations
    public CandidateProfile? CandidateProfile { get; private set; }
    public JobPosting? JobPosting { get; private set; }

    private SavedJob() { }

    public static SavedJob Create(Guid candidateProfileId, Guid jobPostingId, DateTime? savedAt = null)
    {
        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId cannot be empty.", nameof(candidateProfileId));
        if (jobPostingId == Guid.Empty)
            throw new ArgumentException("JobPostingId cannot be empty.", nameof(jobPostingId));

        return new SavedJob
        {
            CandidateProfileId = candidateProfileId,
            JobPostingId = jobPostingId,
            SavedAt = savedAt ?? DateTime.UtcNow
        };
    }
}
