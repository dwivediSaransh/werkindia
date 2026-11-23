using IndiaWorks.Domain.E06;

namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// The candidate's credentials, assets and privacy state after a successful patch.
///
/// A product-facing read model that never carries an EF entity, and it reuses the progressive
/// profile views already published by the profile query slice (IW8-122) so the read and write
/// stories cannot drift into two representations of the same facts.
///
/// The credential projection reports only that a protected credential number exists; the hash, the
/// encrypted value and the masked display are never part of a response. Consent is reported as
/// data and is never derived from, or overridden by, commercial or entitlement state.
/// </summary>
/// <param name="ProfileId">Candidate profile id.</param>
/// <param name="DiscoverabilityStatus">
/// Canonical discoverability after the patch, always consistent with the talent-pool consent that
/// was committed alongside it.
/// </param>
/// <param name="VisibilityStatus">Canonical profile visibility status, unchanged by this slice.</param>
/// <param name="Credentials">Credentials after the patch, ordered by credential type then issue date.</param>
/// <param name="Assets">Assets after the patch, ordered by asset type.</param>
/// <param name="Consents">
/// Consent records after the patch, ordered by purpose then notice version, including the
/// talent-pool discovery consent.
/// </param>
public sealed record CandidateCredentialsAssetsAndPrivacyView(
    Guid ProfileId,
    CandidateDiscoverability DiscoverabilityStatus,
    CandidateVisibilityStatus VisibilityStatus,
    IReadOnlyList<CandidateCredentialView> Credentials,
    IReadOnlyList<CandidateAssetView> Assets,
    IReadOnlyList<CandidateConsentView> Consents);

/// <summary>
/// Result of patching the candidate's credentials, assets and talent-pool visibility consent.
///
/// A failure result never carries profile data, so a rejected or unauthorised patch cannot leak
/// candidate information to the caller.
/// </summary>
/// <param name="IsSuccess">True only when the patch was applied and committed.</param>
/// <param name="Profile">The resulting credentials/assets/privacy state, or <c>null</c> on failure.</param>
/// <param name="ErrorCode">Stable machine-readable code, or <c>null</c> on success.</param>
/// <param name="ErrorMessage">Human-readable detail, or <c>null</c> on success.</param>
public sealed record UpdateCandidateCredentialsAssetsAndPrivacyResult(
    bool IsSuccess,
    CandidateCredentialsAssetsAndPrivacyView? Profile,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static UpdateCandidateCredentialsAssetsAndPrivacyResult Ok(
        CandidateCredentialsAssetsAndPrivacyView profile) =>
        new(true, profile);

    public static UpdateCandidateCredentialsAssetsAndPrivacyResult Fail(string errorCode, string errorMessage) =>
        new(false, null, errorCode, errorMessage);
}
