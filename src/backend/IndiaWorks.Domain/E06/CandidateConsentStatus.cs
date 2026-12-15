namespace IndiaWorks.Domain.E06;

/// <summary>
/// Lifecycle of a single purpose-scoped candidate consent record. A record starts
/// <see cref="Pending"/> (no consent given), becomes <see cref="Granted"/> only through an
/// explicit candidate action, and can then be <see cref="Withdrawn"/> or <see cref="Expired"/>.
/// Granted/withdrawn/expiry timestamps are retained as auditable history and are never cleared.
/// </summary>
public enum CandidateConsentStatus
{
    Pending = 1,
    Granted = 2,
    Withdrawn = 3,
    Expired = 4
}
