using System;

namespace IndiaWorks.Domain.E11;

/// <summary>
/// Audit trail for candidate search queries, storing query metadata and counts without candidate PII.
/// </summary>
public sealed class CandidateSearchAudit
{
    public Guid Id { get; private set; }
    public Guid OrganisationId { get; private set; }
    public Guid EmployerUserAccountId { get; private set; }
    public Guid? JobPostingId { get; private set; }
    public string? FilterHash { get; private set; }
    public int ResultCount { get; private set; }
    public Guid? EntitlementUsageEventId { get; private set; }
    public DateTime SearchedAt { get; private set; }

    private CandidateSearchAudit() { }

    public static CandidateSearchAudit Create(
        Guid organisationId,
        Guid employerUserAccountId,
        string? filterHash = null,
        int resultCount = 0,
        Guid? jobPostingId = null,
        Guid? entitlementUsageEventId = null)
    {
        if (organisationId == Guid.Empty)
            throw new ArgumentException("OrganisationId must not be empty.", nameof(organisationId));
        if (employerUserAccountId == Guid.Empty)
            throw new ArgumentException("EmployerUserAccountId must not be empty.", nameof(employerUserAccountId));

        return new CandidateSearchAudit
        {
            Id = Guid.NewGuid(),
            OrganisationId = organisationId,
            EmployerUserAccountId = employerUserAccountId,
            FilterHash = filterHash,
            ResultCount = resultCount,
            JobPostingId = jobPostingId,
            EntitlementUsageEventId = entitlementUsageEventId,
            SearchedAt = DateTime.UtcNow
        };
    }
}
