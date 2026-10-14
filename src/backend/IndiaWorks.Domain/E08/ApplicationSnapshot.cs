using System;

namespace IndiaWorks.Domain.E08;

/// <summary>
/// Captures the immutable snapshot of candidate and job state at the time of application submission.
/// </summary>
public sealed class ApplicationSnapshot
{
    public Guid CandidateApplicationId { get; private set; }
    public string CandidateSnapshotJson { get; private set; } = string.Empty;
    public string JobSnapshotJson { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    // Navigation
    public CandidateApplication? Application { get; private set; }

    private ApplicationSnapshot() { }

    public static ApplicationSnapshot Create(
        Guid candidateApplicationId,
        string candidateSnapshotJson,
        string jobSnapshotJson,
        DateTime? createdAt = null)
    {
        if (candidateApplicationId == Guid.Empty)
            throw new ArgumentException("CandidateApplicationId cannot be empty.", nameof(candidateApplicationId));
        if (string.IsNullOrWhiteSpace(candidateSnapshotJson))
            throw new ArgumentException("CandidateSnapshotJson cannot be empty.", nameof(candidateSnapshotJson));
        if (string.IsNullOrWhiteSpace(jobSnapshotJson))
            throw new ArgumentException("JobSnapshotJson cannot be empty.", nameof(jobSnapshotJson));

        return new ApplicationSnapshot
        {
            CandidateApplicationId = candidateApplicationId,
            CandidateSnapshotJson = candidateSnapshotJson,
            JobSnapshotJson = jobSnapshotJson,
            CreatedAt = createdAt ?? DateTime.UtcNow
        };
    }
}
