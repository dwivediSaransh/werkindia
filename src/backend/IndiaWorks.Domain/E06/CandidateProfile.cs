namespace IndiaWorks.Domain.E06;

/// <summary>
/// Lightweight candidate profile created automatically after candidate persona first use.
/// No resume/education required. Links to UserAccount for identity.
/// </summary>
public sealed class CandidateProfile
{
    public Guid Id { get; private set; }
    public Guid UserAccountId { get; private set; }
    public string? DisplayName { get; private set; }
    public CandidateProfileStatus ProfileStatus { get; private set; }
    public CandidateVisibilityStatus VisibilityStatus { get; private set; }

    /// <summary>
    /// Talent-pool discoverability from the approved candidate privacy contract. Defaults to
    /// <see cref="CandidateDiscoverability.AppliedJobsOnly"/> so a new profile is never
    /// discoverable to employers until the candidate explicitly opts in. This is the canonical
    /// discoverability fact and must not be duplicated by a parallel entity.
    /// </summary>
    public CandidateDiscoverability DiscoverabilityStatus { get; private set; }

    public DateTime CreatedAt { get; private set; }

    private CandidateProfile() { }

    public static CandidateProfile Create(Guid userAccountId, string? displayName = null)
    {
        if (userAccountId == Guid.Empty)
            throw new ArgumentException("UserAccountId must not be empty.", nameof(userAccountId));

        return new CandidateProfile
        {
            Id = Guid.NewGuid(),
            UserAccountId = userAccountId,
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim(),
            ProfileStatus = CandidateProfileStatus.Active,
            VisibilityStatus = CandidateVisibilityStatus.Limited,
            DiscoverabilityStatus = CandidateDiscoverability.AppliedJobsOnly,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void UpdateDisplayName(string? displayName)
    {
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim();
    }

    public void SetVisibility(CandidateVisibilityStatus status)
    {
        VisibilityStatus = status;
    }

    public void SetStatus(CandidateProfileStatus status)
    {
        ProfileStatus = status;
    }

    /// <summary>
    /// Sets talent-pool discoverability. Discoverability is a candidate privacy decision and is
    /// never derived from, or overridden by, subscription, payment or entitlement state.
    /// </summary>
    public void SetDiscoverability(CandidateDiscoverability discoverability)
    {
        if (!Enum.IsDefined(discoverability))
            throw new ArgumentOutOfRangeException(nameof(discoverability), $"'{discoverability}' is not a supported discoverability value.");

        DiscoverabilityStatus = discoverability;
    }

    /// <summary>
    /// True only when the candidate has explicitly opted in to being searchable by verified
    /// employers.
    /// </summary>
    public bool IsSearchableByVerifiedEmployers() =>
        DiscoverabilityStatus == CandidateDiscoverability.SearchableVerifiedEmployers;
}
