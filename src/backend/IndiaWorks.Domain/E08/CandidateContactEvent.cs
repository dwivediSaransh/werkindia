using System;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Domain.E08;

/// <summary>
/// Audits candidate direct outreach attempts (CALL, WHATSAPP, CHAT, SMS) without exposing contact data to analytics.
/// </summary>
public sealed class CandidateContactEvent
{
    public Guid Id { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public Guid JobPostingId { get; private set; }
    public Guid? CandidateApplicationId { get; private set; }
    public ContactChannel Channel { get; private set; }
    public string? Outcome { get; private set; }
    public DateTime OccurredAt { get; private set; }

    // Navigations
    public CandidateProfile? CandidateProfile { get; private set; }
    public JobPosting? JobPosting { get; private set; }
    public CandidateApplication? CandidateApplication { get; private set; }

    private CandidateContactEvent() { }

    public static CandidateContactEvent Create(
        Guid candidateProfileId,
        Guid jobPostingId,
        ContactChannel channel,
        Guid? candidateApplicationId = null,
        string? outcome = null,
        DateTime? occurredAt = null)
    {
        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId cannot be empty.", nameof(candidateProfileId));
        if (jobPostingId == Guid.Empty)
            throw new ArgumentException("JobPostingId cannot be empty.", nameof(jobPostingId));

        return new CandidateContactEvent
        {
            Id = Guid.NewGuid(),
            CandidateProfileId = candidateProfileId,
            JobPostingId = jobPostingId,
            CandidateApplicationId = candidateApplicationId,
            Channel = channel,
            Outcome = outcome,
            OccurredAt = occurredAt ?? DateTime.UtcNow
        };
    }
}
