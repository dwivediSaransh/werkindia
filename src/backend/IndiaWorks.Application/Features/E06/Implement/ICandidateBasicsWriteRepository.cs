using IndiaWorks.Domain.E06;

namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// The tracked state needed to patch a candidate's own basics and preferences: the profile
/// header, its single work-preference record and its location preferences.
///
/// This is a write aggregate, so it deliberately exposes the tracked domain entities. The
/// application service mutates them through domain behaviour only and then commits once; EF
/// entities are never returned to a transport layer.
/// </summary>
public sealed record CandidateBasicsAggregate(
    CandidateProfile Profile,
    CandidateWorkPreference? WorkPreference,
    IReadOnlyList<CandidateLocationPreference> LocationPreferences);

/// <summary>
/// Write port for a candidate's own basics and preferences.
///
/// The port is intentionally narrow: it can only reach the candidate's own profile, its
/// work-preference record and its location preferences. Occupations, education, skills,
/// languages, credentials, assets, consent and discoverability are owned by other stories and
/// are not reachable from here, so this slice cannot widen its own scope by accident.
/// </summary>
public interface ICandidateBasicsWriteRepository
{
    /// <summary>
    /// Loads the tracked profile owned by the supplied user account together with its work
    /// preference and location preferences. Returns <c>null</c> when the account has no profile.
    /// </summary>
    Task<CandidateBasicsAggregate?> GetByUserAccountIdAsync(
        Guid userAccountId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads a single tracked profile by id. Returns <c>null</c> when no such profile exists; the
    /// caller must prove ownership before mutating anything.
    /// </summary>
    Task<CandidateBasicsAggregate?> GetByIdAsync(
        Guid candidateProfileId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// True when the supplied canonical E03 geography exists. Used to reject a default location
    /// that references an unknown geography with a stable validation code instead of a foreign
    /// key failure.
    /// </summary>
    Task<bool> GeographyExistsAsync(Guid geographyId, CancellationToken cancellationToken = default);

    /// <summary>Stages a new work-preference record for the candidate profile.</summary>
    Task AddWorkPreferenceAsync(
        CandidateWorkPreference workPreference,
        CancellationToken cancellationToken = default);

    /// <summary>Stages removal of the candidate's work-preference record.</summary>
    Task RemoveWorkPreferenceAsync(
        CandidateWorkPreference workPreference,
        CancellationToken cancellationToken = default);

    /// <summary>Stages a new location preference for the candidate profile.</summary>
    Task AddLocationPreferenceAsync(
        CandidateLocationPreference locationPreference,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Commits every staged change in one transaction. Called exactly once per successful patch so
    /// a partially applied edit is never observable.
    /// </summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
