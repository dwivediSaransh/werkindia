using IndiaWorks.Domain.E06;

namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// The tracked state needed to patch a candidate's own credentials, assets and talent-pool
/// visibility consent: the profile header plus its credential, asset and consent records.
///
/// This is a write aggregate, so it deliberately exposes the tracked domain entities. The
/// application service mutates them through domain behaviour only and then commits once; EF
/// entities are never returned to a transport layer.
/// </summary>
/// <param name="Profile">
/// The tracked profile header, used to prove ownership and to carry the canonical discoverability
/// flag. Discoverability is a property of the profile, not a parallel entity.
/// </param>
/// <param name="Credentials">All tracked credentials of the profile.</param>
/// <param name="Assets">All tracked assets of the profile.</param>
/// <param name="Consents">
/// All tracked consent records of the profile. Consent history is never deleted: withdrawal
/// mutates the existing record so the auditable lifecycle is preserved.
/// </param>
public sealed record CandidateCredentialAssetPrivacyAggregate(
    CandidateProfile Profile,
    IReadOnlyList<CandidateCredential> Credentials,
    IReadOnlyList<CandidateAsset> Assets,
    IReadOnlyList<CandidateConsent> Consents);

/// <summary>
/// Write port for a candidate's own credentials, assets and talent-pool visibility consent.
///
/// The port is intentionally narrow: it can only reach the candidate's own profile, its
/// credential, asset and consent records, and the taxonomy existence of a credential or asset
/// type. Occupations, education, skills, languages, work preferences and location preferences are
/// owned by other stories (IW8-123, IW8-124) and are not reachable from here, so this slice cannot
/// widen its own scope by accident.
///
/// The taxonomy checks are bounded existence queries, so an unknown credential or asset type is
/// rejected with a stable validation code instead of surfacing a foreign key failure.
/// </summary>
public interface ICandidateCredentialAssetPrivacyWriteRepository
{
    /// <summary>
    /// Loads the tracked profile owned by the supplied user account together with its credentials,
    /// assets and consents. Returns <c>null</c> when the account has no profile.
    /// </summary>
    Task<CandidateCredentialAssetPrivacyAggregate?> GetByUserAccountIdAsync(
        Guid userAccountId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads a single tracked profile by id together with its credentials, assets and consents.
    /// Returns <c>null</c> when no such profile exists; the caller must prove ownership before
    /// mutating anything.
    /// </summary>
    Task<CandidateCredentialAssetPrivacyAggregate?> GetByIdAsync(
        Guid candidateProfileId,
        CancellationToken cancellationToken = default);

    /// <summary>True when the supplied canonical E03 taxonomy credential type exists.</summary>
    Task<bool> CredentialTypeExistsAsync(long credentialTypeId, CancellationToken cancellationToken = default);

    /// <summary>True when the supplied canonical E03 taxonomy asset type exists.</summary>
    Task<bool> AssetTypeExistsAsync(long assetTypeId, CancellationToken cancellationToken = default);

    /// <summary>Stages a new credential for the candidate profile.</summary>
    Task AddCredentialAsync(CandidateCredential credential, CancellationToken cancellationToken = default);

    /// <summary>Stages removal of a credential.</summary>
    Task RemoveCredentialAsync(CandidateCredential credential, CancellationToken cancellationToken = default);

    /// <summary>Stages a new asset for the candidate profile.</summary>
    Task AddAssetAsync(CandidateAsset asset, CancellationToken cancellationToken = default);

    /// <summary>Stages removal of an asset.</summary>
    Task RemoveAssetAsync(CandidateAsset asset, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stages a new consent record for the candidate profile. Consent records are only ever added
    /// or mutated; they are never removed, so the consent lifecycle stays auditable.
    /// </summary>
    Task AddConsentAsync(CandidateConsent consent, CancellationToken cancellationToken = default);

    /// <summary>
    /// Commits every staged change in one transaction. Called exactly once per successful patch so
    /// a partially applied edit is never observable.
    /// </summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
