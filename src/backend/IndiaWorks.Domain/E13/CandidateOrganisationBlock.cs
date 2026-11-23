using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Domain.E13;

/// <summary>
/// Tracks a block applied by a candidate against an organisation.
/// One (OrganisationId, CandidateProfileId) pair may hold only one block record,
/// enforcing a unique candidate/organisation safety boundary.
///
/// The entity belongs to EP-13 (Trust, admin and analytics) in the v7 unified SaaS flow.
/// It is a distinct, persistent concept: it is not an OrganisationCandidateUnlock
/// (which grants commercial access) and not a CandidateContactReveal (which discloses
/// raw contact data). It is also separate from EmployerCandidateRelationship (which
/// tracks talent-pool recruiting state).
/// </summary>
public sealed class CandidateOrganisationBlock
{
    public const int MaxReasonLength = 2000;

    public Guid Id { get; private set; }
    public Guid OrganisationId { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public Guid InitiatorUserId { get; private set; }
    public string? Reason { get; private set; }
    public CandidateOrganisationBlockStatus Status { get; private set; } = CandidateOrganisationBlockStatus.Active;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    // Navigations
    public Organisation? Organisation { get; private set; }
    public CandidateProfile? CandidateProfile { get; private set; }
    public UserAccount? InitiatorUserAccount { get; private set; }

    private CandidateOrganisationBlock() { }

    public static CandidateOrganisationBlock Create(
        Guid organisationId,
        Guid candidateProfileId,
        Guid initiatorUserId,
        string? reason = null,
        CandidateOrganisationBlockStatus status = CandidateOrganisationBlockStatus.Active)
    {
        if (organisationId == Guid.Empty)
            throw new ArgumentException("OrganisationId must not be empty.", nameof(organisationId));
        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId must not be empty.", nameof(candidateProfileId));
        if (initiatorUserId == Guid.Empty)
            throw new ArgumentException("InitiatorUserId must not be empty.", nameof(initiatorUserId));

        if (!Enum.IsDefined(status))
            throw new ArgumentOutOfRangeException(
                nameof(status),
                status,
                $"'{status}' is not a supported block status.");

        // A null reason is the documented default (no reason supplied); whitespace is rejected.
        string? normalizedReason = null;
        if (reason is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(reason);
            if (reason.Length > MaxReasonLength)
                throw new ArgumentOutOfRangeException(
                    nameof(reason),
                    $"Reason cannot exceed {MaxReasonLength} characters.");
            normalizedReason = reason.Trim();
        }

        var now = DateTime.UtcNow;
        return new CandidateOrganisationBlock
        {
            Id = Guid.NewGuid(),
            OrganisationId = organisationId,
            CandidateProfileId = candidateProfileId,
            InitiatorUserId = initiatorUserId,
            Reason = normalizedReason,
            Status = status,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void Activate()
    {
        if (Status == CandidateOrganisationBlockStatus.Active)
            throw new InvalidOperationException($"Already {Status}.");
        if (Status != CandidateOrganisationBlockStatus.Inactive)
            throw new InvalidOperationException($"Cannot activate from {Status} state.");

        Status = CandidateOrganisationBlockStatus.Active;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Inactivate()
    {
        if (Status == CandidateOrganisationBlockStatus.Inactive)
            throw new InvalidOperationException($"Already {Status}.");
        if (Status != CandidateOrganisationBlockStatus.Active)
            throw new InvalidOperationException($"Cannot inactivate from {Status} state.");

        Status = CandidateOrganisationBlockStatus.Inactive;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateReason(string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (reason.Length > MaxReasonLength)
            throw new ArgumentOutOfRangeException(
                nameof(reason),
                $"Reason cannot exceed {MaxReasonLength} characters.");

        Reason = reason.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public void Unblock(string? reason = null)
    {
        Inactivate();
        if (reason != null)
        {
            UpdateReason(reason);
        }
    }
}
