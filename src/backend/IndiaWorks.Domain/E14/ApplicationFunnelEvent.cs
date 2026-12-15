using System;

namespace IndiaWorks.Domain.E14;

public enum ApplicationFunnelStage
{
    Viewed,
    ApplyStarted,
    Applied,
    Reviewed,
    Shortlisted,
    InterviewScheduled,
    Offered,
    Hired,
    Rejected,
    Withdrawn
}

/// <summary>
/// Privacy-safe application funnel analytics event (IW8-254).
/// Tracks the candidate application progression across stages with IDs only.
/// Contains no raw candidate PII.
/// </summary>
public sealed class ApplicationFunnelEvent
{
    public Guid Id { get; private set; }
    public Guid JobPostingId { get; private set; }
    public Guid OrganisationId { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public Guid? CandidateApplicationId { get; private set; }
    public ApplicationFunnelStage Stage { get; private set; }
    public Guid? ActorUserAccountId { get; private set; }
    public string? Source { get; private set; }
    public DateTime OccurredAt { get; private set; }

    private ApplicationFunnelEvent() { }

    public static ApplicationFunnelEvent Create(
        Guid jobPostingId,
        Guid organisationId,
        Guid candidateProfileId,
        ApplicationFunnelStage stage,
        Guid? candidateApplicationId = null,
        Guid? actorUserAccountId = null,
        string? source = null,
        DateTime? occurredAt = null)
    {
        if (jobPostingId == Guid.Empty)
            throw new ArgumentException("JobPostingId must not be empty.", nameof(jobPostingId));

        if (organisationId == Guid.Empty)
            throw new ArgumentException("OrganisationId must not be empty.", nameof(organisationId));

        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId must not be empty.", nameof(candidateProfileId));

        return new ApplicationFunnelEvent
        {
            Id = Guid.NewGuid(),
            JobPostingId = jobPostingId,
            OrganisationId = organisationId,
            CandidateProfileId = candidateProfileId,
            CandidateApplicationId = candidateApplicationId,
            Stage = stage,
            ActorUserAccountId = actorUserAccountId,
            Source = source,
            OccurredAt = occurredAt ?? DateTime.UtcNow
        };
    }
}
