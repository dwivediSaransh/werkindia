using IndiaWorks.Domain.E06;

namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// One professional credential the candidate declares, referencing the canonical E03 credential
/// type taxonomy.
///
/// Identity is the credential's own <see cref="Id"/>, because the approved IW8-118 model explicitly
/// allows a candidate to hold the same credential type more than once (for example licences issued
/// by different authorities). A supplied <see cref="Id"/> addresses an existing credential of the
/// caller's own profile; an empty id creates a new one. Verification status and the protected
/// credential number are deliberately not part of this contract: protected value ingestion belongs
/// to the IW8-118 domain behaviour and the E02 verification lifecycle is owned by the verification
/// workflow, so a candidate self-service patch can never introduce a raw credential number or set a
/// verification status.
/// </summary>
/// <param name="CredentialTypeId">Canonical E03 taxonomy credential type id.</param>
/// <param name="Issuer">Optional issuing authority.</param>
/// <param name="IssueDate">Optional issue date.</param>
/// <param name="ExpiryDate">Optional expiry date; must not precede the issue date.</param>
/// <param name="Id">
/// Existing credential id to update, or <see cref="Guid.Empty"/> to create a new credential.
/// </param>
public sealed record CandidateCredentialInput(
    long CredentialTypeId,
    string? Issuer = null,
    DateOnly? IssueDate = null,
    DateOnly? ExpiryDate = null,
    Guid Id = default);

/// <summary>
/// One asset the candidate owns, has access to, or rents, referencing the canonical E03 asset type
/// taxonomy. The merge key is the taxonomy asset type id, matching
/// <c>UX_CandidateAssets_Profile_AssetType</c>, so a candidate records a given asset type at most
/// once and ownership/access is expressed as the status of that single record.
/// </summary>
/// <param name="AssetTypeId">Canonical E03 taxonomy asset type id.</param>
/// <param name="OwnershipStatus">How the candidate holds the asset: owned, access or rental.</param>
public sealed record CandidateAssetInput(
    long AssetTypeId,
    AssetOwnershipStatus OwnershipStatus = AssetOwnershipStatus.Owned);

/// <summary>
/// The candidate's explicit talent-pool visibility decision.
///
/// This is the only place where a candidate self-service patch may change discoverability, and it
/// is expressed as a privacy decision rather than a commercial one:
/// <list type="bullet">
/// <item><description>
/// <see cref="Discoverability"/> carries the requested canonical
/// <see cref="CandidateDiscoverability"/> value.
/// </description></item>
/// <item><description>
/// <see cref="GrantTalentPoolConsent"/> records (or withdraws) the purpose-scoped
/// <see cref="CandidateConsentPurpose.TalentPoolDiscovery"/> consent that makes searchability
/// legitimate, against <see cref="NoticeVersion"/>.
/// </description></item>
/// </list>
/// Requesting <see cref="CandidateDiscoverability.SearchableVerifiedEmployers"/> is only accepted
/// while an active talent-pool consent exists after this patch; otherwise the request fails closed
/// with <c>TALENT_POOL_CONSENT_REQUIRED</c>.
/// </summary>
/// <param name="Discoverability">Requested discoverability value, or <c>null</c> to leave it unchanged.</param>
/// <param name="GrantTalentPoolConsent">
/// <c>true</c> grants talent-pool discovery consent, <c>false</c> withdraws it, <c>null</c> leaves
/// the consent untouched.
/// </param>
/// <param name="NoticeVersion">
/// Privacy notice version the consent decision is recorded against. Required when
/// <paramref name="GrantTalentPoolConsent"/> is supplied.
/// </param>
/// <param name="ConsentExpiresAt">
/// Optional consent expiry. When supplied it must be in the future, so a consent cannot be granted
/// already lapsed.
/// </param>
public sealed record CandidateTalentPoolPrivacyPatch(
    CandidateDiscoverability? Discoverability = null,
    bool? GrantTalentPoolConsent = null,
    string? NoticeVersion = null,
    DateTime? ConsentExpiresAt = null);

/// <summary>
/// Request to patch the authenticated candidate's own credentials, assets and talent-pool
/// visibility consent.
///
/// Every part is optional and independent, so the candidate can complete one section at a time.
/// Occupations, education, skills, languages, work preferences and location preferences are owned
/// by their own stories and are deliberately not part of this contract.
/// </summary>
/// <param name="CallerUserAccountId">
/// Authenticated user account id of the caller. Ownership of the addressed profile is always
/// proven against this value on the server, so a caller can never patch another candidate.
/// </param>
/// <param name="CandidateProfileId">
/// Optional explicit profile id. When omitted the caller's own profile is resolved from
/// <paramref name="CallerUserAccountId"/>.
/// </param>
/// <param name="Credentials">
/// Credential collection patch; <c>Set(null)</c> clears all credentials. The merge key is the
/// credential's own id, so a removal addresses a specific credential rather than a credential type.
/// </param>
/// <param name="Assets">Asset collection patch; <c>Set(null)</c> clears all assets.</param>
/// <param name="TalentPoolPrivacy">
/// Talent-pool visibility consent/discoverability patch; <c>Set(null)</c> withdraws the
/// talent-pool consent and returns discoverability to the approved default.
/// </param>
/// <param name="CorrelationId">Optional caller-supplied correlation id for tracing.</param>
public sealed record UpdateCandidateCredentialsAssetsAndPrivacyRequest(
    Guid CallerUserAccountId,
    Guid? CandidateProfileId = null,
    PatchValue<CandidateCollectionPatch<CandidateCredentialInput, Guid>> Credentials = default,
    PatchValue<CandidateCollectionPatch<CandidateAssetInput, long>> Assets = default,
    PatchValue<CandidateTalentPoolPrivacyPatch> TalentPoolPrivacy = default,
    string? CorrelationId = null);
