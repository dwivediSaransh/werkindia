namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// Read port for the candidate's own progressive profile.
///
/// The port is read-only by design: the query story must not mutate candidate state, and
/// no write surface is exposed here for other features to reuse accidentally.
/// </summary>
public interface ICandidateProfileQueryRepository
{
    /// <summary>
    /// Loads the candidate profile owned by the supplied user account, including the
    /// progressive-profile collections. Returns <c>null</c> when the account has no profile.
    /// </summary>
    Task<CandidateProfileSnapshot?> GetByUserAccountIdAsync(
        Guid userAccountId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads a single candidate profile by its id. Returns <c>null</c> when no such profile
    /// exists; the caller is responsible for proving ownership before returning any payload.
    /// </summary>
    Task<CandidateProfileSnapshot?> GetByIdAsync(
        Guid candidateProfileId,
        CancellationToken cancellationToken = default);
}
