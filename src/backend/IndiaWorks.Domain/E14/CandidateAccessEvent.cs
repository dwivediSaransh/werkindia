using System;

namespace IndiaWorks.Domain.E14;

public enum CandidateAccessAction
{
    SearchResult,
    ProfileView,
    ContactReveal,
    CvDownload,
    Export,
    Unlock,
    Paywall
}

/// <summary>
/// Privacy-safe access audit event for candidate profile access and unlocks (IW8-254).
/// Stores only identifiers and actions; contains no raw candidate PII (no phone, email, Aadhaar).
/// </summary>
public sealed class CandidateAccessEvent
{
    public Guid Id { get; private set; }
    public Guid OrganisationId { get; private set; }
    public Guid EmployerUserAccountId { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public Guid? JobPostingId { get; private set; }
    public CandidateAccessAction Action { get; private set; }
    public string? CorrelationId { get; private set; }
    public DateTime OccurredAt { get; private set; }

    private CandidateAccessEvent() { }

    public static CandidateAccessEvent Create(
        Guid organisationId,
        Guid employerUserAccountId,
        Guid candidateProfileId,
        CandidateAccessAction action,
        Guid? jobPostingId = null,
        string? correlationId = null,
        DateTime? occurredAt = null)
    {
        if (organisationId == Guid.Empty)
            throw new ArgumentException("OrganisationId must not be empty.", nameof(organisationId));

        if (employerUserAccountId == Guid.Empty)
            throw new ArgumentException("EmployerUserAccountId must not be empty.", nameof(employerUserAccountId));

        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId must not be empty.", nameof(candidateProfileId));

        return new CandidateAccessEvent
        {
            Id = Guid.NewGuid(),
            OrganisationId = organisationId,
            EmployerUserAccountId = employerUserAccountId,
            CandidateProfileId = candidateProfileId,
            JobPostingId = jobPostingId,
            Action = action,
            CorrelationId = correlationId,
            OccurredAt = occurredAt ?? DateTime.UtcNow
        };
    }
}
