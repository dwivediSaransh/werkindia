namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// Stable machine-readable error codes for the candidate credentials/assets and talent-pool
/// visibility consent update service.
///
/// Transport layers map these codes without re-deriving them, and the vocabulary reuses the
/// platform codes already published by the profile query, basics-patch and structured-collections
/// slices (<c>VALIDATION_FAILED</c>, <c>FORBIDDEN</c>, <c>CANDIDATE_PROFILE_NOT_FOUND</c>) plus
/// reference-lookup codes in the same style as <c>GEOGRAPHY_NOT_FOUND</c>.
/// </summary>
public static class UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes
{
    /// <summary>The patch was rejected because an input or domain invariant was not satisfied.</summary>
    public const string ValidationFailed = "VALIDATION_FAILED";

    /// <summary>The addressed candidate profile is not owned by the authenticated account.</summary>
    public const string Forbidden = "FORBIDDEN";

    /// <summary>The authenticated account has no candidate profile to patch.</summary>
    public const string CandidateProfileNotFound = "CANDIDATE_PROFILE_NOT_FOUND";

    /// <summary>A credential references a taxonomy credential type that does not exist.</summary>
    public const string CredentialTypeNotFound = "CREDENTIAL_TYPE_NOT_FOUND";

    /// <summary>An asset references a taxonomy asset type that does not exist.</summary>
    public const string AssetTypeNotFound = "ASSET_TYPE_NOT_FOUND";

    /// <summary>
    /// The patch would make the candidate discoverable to verified employers without an active
    /// talent-pool consent. Discoverability is a candidate privacy decision, so it fails closed
    /// rather than being granted implicitly.
    /// </summary>
    public const string TalentPoolConsentRequired = "TALENT_POOL_CONSENT_REQUIRED";
}
