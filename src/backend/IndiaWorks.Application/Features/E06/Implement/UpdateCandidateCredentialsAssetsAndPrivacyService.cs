using System.Diagnostics;
using IndiaWorks.Domain.E06;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// Patches the authenticated candidate's own professional credentials, assets and talent-pool
/// visibility consent.
///
/// Editing model. Credentials and assets each follow the same replace/merge contract already
/// published by the structured-collections slice (IW8-124), and the two styles are mutually
/// exclusive so the resulting set is never ambiguous:
/// <list type="bullet">
/// <item><description>
/// <b>Replace</b> - the supplied records are the exact set. A supplied record addresses an existing
/// record through that collection's own identity key, the supplied values are applied, and any
/// existing record whose key is not present is removed. An empty list (or <c>Set(null)</c>) clears
/// the collection.
/// </description></item>
/// <item><description>
/// <b>Merge</b> - <c>Upsert</c> creates or overwrites the record at that key and <c>Remove</c>
/// deletes the addressed keys. Removing a key that is not present is a no-op, so a retried request
/// is idempotent.
/// </description></item>
/// </list>
///
/// Merge keys are the model's own identity keys, so no parallel identity concept is introduced:
/// credential = the credential's own id, because the approved IW8-118 model explicitly allows a
/// candidate to hold the same credential type more than once (for example licences issued by
/// different authorities); asset = the taxonomy asset type id, matching
/// <c>UX_CandidateAssets_Profile_AssetType</c>. A duplicate key inside one request is rejected
/// rather than silently collapsed. Verification status and the protected credential number are
/// never settable here: they belong to the verification workflow and to protected-value ingestion.
///
/// Talent-pool visibility. Discoverability is the canonical privacy flag on the candidate profile,
/// never a parallel entity, and it is gated on an explicit, purpose-scoped
/// <see cref="CandidateConsentPurpose.TalentPoolDiscovery"/> consent:
/// <list type="bullet">
/// <item><description>
/// Granting that consent is the candidate's explicit opt-in; it promotes discoverability to
/// <see cref="CandidateDiscoverability.SearchableVerifiedEmployers"/> unless the candidate has
/// explicitly chosen <see cref="CandidateDiscoverability.Private"/> or asked for another value.
/// </description></item>
/// <item><description>
/// Requesting <see cref="CandidateDiscoverability.SearchableVerifiedEmployers"/> without an active
/// talent-pool consent fails closed with <c>TALENT_POOL_CONSENT_REQUIRED</c>, so searchability can
/// never be granted implicitly.
/// </description></item>
/// <item><description>
/// Withdrawing the consent (or <c>Set(null)</c>) demotes searchability back to
/// <see cref="CandidateDiscoverability.AppliedJobsOnly"/>, the approved default.
/// </description></item>
/// </list>
/// Consent history is auditable: a withdrawal mutates the existing record instead of deleting it,
/// so no consent decision is ever erased. No commercial, subscription, entitlement or payment state
/// is consulted anywhere in this slice and none of it can override these privacy rules.
///
/// Ordering is fixed and fail-closed: validate the request shape, load only the caller's own
/// profile, prove ownership, build and validate the complete plan (taxonomy references, duplicate
/// keys, consent/discoverability consistency), then mutate and commit once. A rejected request never
/// mutates state and never returns profile data.
///
/// Logs carry a masked caller reference, the profile id, the patched section names, the outcome and
/// the elapsed time - never a display name, contact value, issuer text, credential value, token or
/// any candidate-supplied free text.
/// </summary>
public sealed class UpdateCandidateCredentialsAssetsAndPrivacyService(
    ICandidateCredentialAssetPrivacyWriteRepository repository,
    ILogger<UpdateCandidateCredentialsAssetsAndPrivacyService> logger,
    TimeProvider timeProvider)
{
    /// <summary>Upper bound for an accepted correlation id, so log input stays bounded.</summary>
    public const int MaxCorrelationIdLength = 100;

    /// <summary>
    /// Upper bound for the number of records one collection patch may carry, so a single request
    /// cannot turn into unbounded validation or write work.
    /// </summary>
    public const int MaxItemsPerCollection = 200;

    /// <summary>
    /// Provenance recorded on a talent-pool consent this slice grants. It is a bounded stable code,
    /// never free text supplied by the caller.
    /// </summary>
    private const string ConsentSource = "CANDIDATE_PROFILE";

    public async Task<UpdateCandidateCredentialsAssetsAndPrivacyResult> UpdateAsync(
        UpdateCandidateCredentialsAssetsAndPrivacyRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var startedAt = Stopwatch.GetTimestamp();

        // 1. Validate the request shape before touching persistence.
        if (request.CallerUserAccountId == Guid.Empty)
        {
            return Reject("CallerUserAccountId must not be empty.", null);
        }

        if (request.CandidateProfileId.HasValue && request.CandidateProfileId.Value == Guid.Empty)
        {
            return Reject("CandidateProfileId must not be empty when supplied.", request.CorrelationId);
        }

        if (!IsAcceptableCorrelationId(request.CorrelationId))
        {
            return Reject(
                $"CorrelationId must be at most {MaxCorrelationIdLength} characters and contain no control characters.",
                null);
        }

        if (!HasAnyPatch(request))
        {
            return Reject(
                "At least one of Credentials, Assets or TalentPoolPrivacy must be supplied to patch.",
                request.CorrelationId);
        }

        var shapeError =
            ValidatePatchShape(request.Credentials, "Credentials") ??
            ValidatePatchShape(request.Assets, "Assets") ??
            ValidateTalentPoolShape(request.TalentPoolPrivacy);

        if (shapeError is not null)
        {
            return Reject(shapeError, request.CorrelationId);
        }

        // 2. Load only the records this use case needs: the caller's own profile aggregate.
        var aggregate = request.CandidateProfileId.HasValue
            ? await repository.GetByIdAsync(request.CandidateProfileId.Value, cancellationToken)
            : await repository.GetByUserAccountIdAsync(request.CallerUserAccountId, cancellationToken);

        if (aggregate is null)
        {
            logger.LogWarning(
                "UpdateCandidateCredentialsAssetsAndPrivacy: no candidate profile found for caller {CallerRef} correlation {CorrelationId}",
                MaskGuid(request.CallerUserAccountId),
                request.CorrelationId ?? "-");

            return UpdateCandidateCredentialsAssetsAndPrivacyResult.Fail(
                UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.CandidateProfileNotFound,
                "No candidate profile exists for the authenticated account.");
        }

        // 3. Authorize ownership before any business mutation.
        if (aggregate.Profile.UserAccountId != request.CallerUserAccountId)
        {
            logger.LogWarning(
                "UpdateCandidateCredentialsAssetsAndPrivacy: caller {CallerRef} denied patch of profile {ProfileId} correlation {CorrelationId}",
                MaskGuid(request.CallerUserAccountId),
                aggregate.Profile.Id,
                request.CorrelationId ?? "-");

            return UpdateCandidateCredentialsAssetsAndPrivacyResult.Fail(
                UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.Forbidden,
                "The candidate profile is not owned by the authenticated account.");
        }

        // 4. Build the complete, fully validated plan before a single record is mutated, so a
        //    rejected request cannot leave a half-applied edit. Domain models validate and normalise
        //    the supplied values, so their ArgumentException/ArgumentOutOfRangeException is
        //    translated to VALIDATION_FAILED - a rejected value is a stable product result rather
        //    than an unhandled failure.
        PlanResult<PrivacyPlan> planned;

        try
        {
            planned = await TryBuildPlanAsync(aggregate, request, cancellationToken);
        }
        catch (Exception exception) when (exception is ArgumentException or ArgumentOutOfRangeException)
        {
            logger.LogWarning(
                "UpdateCandidateCredentialsAssetsAndPrivacy rejected for profile {ProfileId}: {Reason} correlation {CorrelationId}",
                aggregate.Profile.Id,
                exception.Message,
                request.CorrelationId ?? "-");

            return UpdateCandidateCredentialsAssetsAndPrivacyResult.Fail(
                UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed,
                exception.Message);
        }

        if (!planned.IsSuccess)
        {
            logger.LogWarning(
                "UpdateCandidateCredentialsAssetsAndPrivacy rejected for profile {ProfileId} code {ErrorCode} correlation {CorrelationId}",
                aggregate.Profile.Id,
                planned.ErrorCode,
                request.CorrelationId ?? "-");

            return UpdateCandidateCredentialsAssetsAndPrivacyResult.Fail(planned.ErrorCode!, planned.ErrorMessage!);
        }

        var plan = planned.Value!;

        // 5. Apply the plan and commit every staged change in one transaction.
        var appliedSections = new List<string>(3);

        await ApplyAsync(aggregate.Profile, plan, appliedSections, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        var view = ToView(aggregate.Profile, plan);

        logger.LogInformation(
            "UpdateCandidateCredentialsAssetsAndPrivacy succeeded for profile {ProfileId} sections {Sections} elapsed {ElapsedMs}ms correlation {CorrelationId}",
            aggregate.Profile.Id,
            string.Join(',', appliedSections),
            Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds,
            request.CorrelationId ?? "-");

        return UpdateCandidateCredentialsAssetsAndPrivacyResult.Ok(view);
    }

    // ---------- Shape validation ----------

    private static bool HasAnyPatch(UpdateCandidateCredentialsAssetsAndPrivacyRequest request) =>
        request.Credentials.IsSpecified ||
        request.Assets.IsSpecified ||
        request.TalentPoolPrivacy.IsSpecified;

    private static string? ValidatePatchShape<TItem, TKey>(
        PatchValue<CandidateCollectionPatch<TItem, TKey>> patch,
        string collectionName)
        where TItem : class
    {
        if (!patch.IsSpecified)
        {
            return null;
        }

        // A null patch is a deliberate clear and needs no further shape checks.
        var value = patch.Value;
        if (value is null)
        {
            return null;
        }

        if (value.Replace is not null && (value.Upsert is not null || value.Remove is not null))
        {
            return $"{collectionName}: Replace cannot be combined with Upsert or Remove because it already defines the exact set.";
        }

        if (value.Replace is null && IsEmpty(value.Upsert) && IsEmpty(value.Remove))
        {
            return $"{collectionName}: a merge patch must supply at least one record to upsert or one key to remove.";
        }

        var count = (value.Replace?.Count ?? 0) + (value.Upsert?.Count ?? 0) + (value.Remove?.Count ?? 0);

        if (count > MaxItemsPerCollection)
        {
            return $"{collectionName}: at most {MaxItemsPerCollection} records may be patched in one request.";
        }

        return null;
    }

    private static string? ValidateTalentPoolShape(PatchValue<CandidateTalentPoolPrivacyPatch> patch)
    {
        if (!patch.IsSpecified)
        {
            return null;
        }

        // A null patch is a deliberate withdrawal and needs no further shape checks.
        var value = patch.Value;
        if (value is null)
        {
            return null;
        }

        if (value.GrantTalentPoolConsent == true)
        {
            return string.IsNullOrWhiteSpace(value.NoticeVersion)
                ? "TalentPoolPrivacy: NoticeVersion is required when granting talent-pool consent."
                : null;
        }

        if (value.NoticeVersion is not null)
        {
            return "TalentPoolPrivacy: NoticeVersion is only meaningful when granting talent-pool consent.";
        }

        if (value.ConsentExpiresAt.HasValue)
        {
            return "TalentPoolPrivacy: ConsentExpiresAt is only meaningful when granting talent-pool consent.";
        }

        if (!value.Discoverability.HasValue && !value.GrantTalentPoolConsent.HasValue)
        {
            return "TalentPoolPrivacy: Discoverability or GrantTalentPoolConsent must be supplied.";
        }

        return null;
    }

    private static bool IsEmpty<T>(IReadOnlyList<T>? values) => values is null || values.Count == 0;

    // ---------- Planning ----------

    private async Task<PlanResult<PrivacyPlan>> TryBuildPlanAsync(
        CandidateCredentialAssetPrivacyAggregate aggregate,
        UpdateCandidateCredentialsAssetsAndPrivacyRequest request,
        CancellationToken cancellationToken)
    {
        var credentials = await PlanCredentialsAsync(aggregate, request, cancellationToken);
        if (!credentials.IsSuccess)
        {
            return PlanResult<PrivacyPlan>.Fail(credentials.ErrorCode!, credentials.ErrorMessage!);
        }

        var assets = await PlanAssetsAsync(aggregate, request, cancellationToken);
        if (!assets.IsSuccess)
        {
            return PlanResult<PrivacyPlan>.Fail(assets.ErrorCode!, assets.ErrorMessage!);
        }

        var privacy = PlanTalentPoolPrivacy(aggregate, request);
        if (!privacy.IsSuccess)
        {
            return PlanResult<PrivacyPlan>.Fail(privacy.ErrorCode!, privacy.ErrorMessage!);
        }

        return PlanResult<PrivacyPlan>.Ok(new PrivacyPlan(
            Credentials: credentials.Value!,
            Assets: assets.Value!,
            Privacy: privacy.Value!));
    }

    private async Task<PlanResult<PlannedCollection<CandidateCredential, CandidateCredentialInput>>> PlanCredentialsAsync(
        CandidateCredentialAssetPrivacyAggregate aggregate,
        UpdateCandidateCredentialsAssetsAndPrivacyRequest request,
        CancellationToken cancellationToken)
    {
        if (!request.Credentials.IsSpecified)
        {
            return Unchanged<CandidateCredential, CandidateCredentialInput>(aggregate.Credentials);
        }

        var profileId = aggregate.Profile.Id;
        var patch = request.Credentials.Value;
        var supplied = patch?.Replace ?? patch?.Upsert ?? [];
        var replaceMode = patch is null || patch.Replace is not null;

        var seenKeys = new HashSet<Guid>();
        var newCredentialCount = 0;

        foreach (var input in supplied)
        {
            if (input.CredentialTypeId <= 0)
            {
                return ValidationFailure<PlannedCollection<CandidateCredential, CandidateCredentialInput>>(
                    "Credentials: CredentialTypeId must be a positive taxonomy credential type id.");
            }

            if (input.Id == Guid.Empty)
            {
                // A new credential receives its own generated id, so at most one new credential can
                // be addressed per request.
                if (++newCredentialCount > 1)
                {
                    return ValidationFailure<PlannedCollection<CandidateCredential, CandidateCredentialInput>>(
                        "Credentials: at most one new credential (no id) may be created per request.");
                }

                continue;
            }

            if (!seenKeys.Add(input.Id))
            {
                return ValidationFailure<PlannedCollection<CandidateCredential, CandidateCredentialInput>>(
                    "Credentials: the same credential id may only appear once per request.");
            }
        }

        // Taxonomy references are proven to exist before anything is staged, so an unknown
        // reference is a stable validation result instead of a foreign key failure.
        foreach (var credentialTypeId in supplied.Select(item => item.CredentialTypeId).Distinct())
        {
            if (!await repository.CredentialTypeExistsAsync(credentialTypeId, cancellationToken))
            {
                return PlanResult<PlannedCollection<CandidateCredential, CandidateCredentialInput>>.Fail(
                    UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.CredentialTypeNotFound,
                    "A credential references a taxonomy credential type that does not exist.");
            }
        }

        var entries = new List<PlannedEntry<CandidateCredential, CandidateCredentialInput>>(supplied.Count);

        foreach (var input in supplied)
        {
            var existing = input.Id == Guid.Empty
                ? null
                : aggregate.Credentials.FirstOrDefault(credential => credential.Id == input.Id);

            if (input.Id != Guid.Empty && existing is null)
            {
                // The addressed credential is not part of the caller's own profile, so it cannot be
                // patched. This is a validation failure rather than an authorization failure because
                // the profile ownership check has already passed.
                return ValidationFailure<PlannedCollection<CandidateCredential, CandidateCredentialInput>>(
                    "Credentials: a supplied credential id does not belong to the candidate profile.");
            }

            var entity = existing ?? CandidateCredential.Create(
                profileId,
                input.CredentialTypeId,
                input.Issuer,
                input.IssueDate,
                input.ExpiryDate);

            entries.Add(new PlannedEntry<CandidateCredential, CandidateCredentialInput>(
                entity,
                IsNew: existing is null,
                input));
        }

        var targetKeys = entries.Select(entry => entry.Entity.Id).ToHashSet();
        var removeKeys = new HashSet<Guid>();

        if (replaceMode)
        {
            removeKeys = aggregate.Credentials
                .Select(credential => credential.Id)
                .Where(key => !targetKeys.Contains(key))
                .ToHashSet();
        }
        else
        {
            foreach (var key in patch!.Remove ?? [])
            {
                if (key == Guid.Empty)
                {
                    return ValidationFailure<PlannedCollection<CandidateCredential, CandidateCredentialInput>>(
                        "Credentials: a removal key must be a non-empty credential id.");
                }

                removeKeys.Add(key);
            }
        }

        var removed = aggregate.Credentials
            .Where(credential => removeKeys.Contains(credential.Id))
            .ToList();

        // A merge keeps every record the request did not address; a replace has already defined the
        // exact set through its supplied records.
        if (!replaceMode)
        {
            foreach (var kept in aggregate.Credentials.Where(credential => !removed.Contains(credential)))
            {
                if (!entries.Any(entry => ReferenceEquals(entry.Entity, kept)))
                {
                    entries.Add(new PlannedEntry<CandidateCredential, CandidateCredentialInput>(
                        kept,
                        IsNew: false,
                        Input: null));
                }
            }
        }

        return PlanResult<PlannedCollection<CandidateCredential, CandidateCredentialInput>>.Ok(
            new PlannedCollection<CandidateCredential, CandidateCredentialInput>(entries, removed, IsPatched: true));
    }

    private async Task<PlanResult<PlannedCollection<CandidateAsset, CandidateAssetInput>>> PlanAssetsAsync(
        CandidateCredentialAssetPrivacyAggregate aggregate,
        UpdateCandidateCredentialsAssetsAndPrivacyRequest request,
        CancellationToken cancellationToken)
    {
        if (!request.Assets.IsSpecified)
        {
            return Unchanged<CandidateAsset, CandidateAssetInput>(aggregate.Assets);
        }

        var profileId = aggregate.Profile.Id;
        var patch = request.Assets.Value;
        var supplied = patch?.Replace ?? patch?.Upsert ?? [];
        var replaceMode = patch is null || patch.Replace is not null;

        var seenKeys = new HashSet<long>();

        foreach (var input in supplied)
        {
            if (input.AssetTypeId <= 0)
            {
                return ValidationFailure<PlannedCollection<CandidateAsset, CandidateAssetInput>>(
                    "Assets: AssetTypeId must be a positive taxonomy asset type id.");
            }

            if (!Enum.IsDefined(input.OwnershipStatus))
            {
                return ValidationFailure<PlannedCollection<CandidateAsset, CandidateAssetInput>>(
                    "Assets: OwnershipStatus must be a defined asset ownership status.");
            }

            if (!seenKeys.Add(input.AssetTypeId))
            {
                return ValidationFailure<PlannedCollection<CandidateAsset, CandidateAssetInput>>(
                    "Assets: the same taxonomy asset type may only appear once per request.");
            }
        }

        foreach (var assetTypeId in supplied.Select(item => item.AssetTypeId).Distinct())
        {
            if (!await repository.AssetTypeExistsAsync(assetTypeId, cancellationToken))
            {
                return PlanResult<PlannedCollection<CandidateAsset, CandidateAssetInput>>.Fail(
                    UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.AssetTypeNotFound,
                    "An asset references a taxonomy asset type that does not exist.");
            }
        }

        var entries = new List<PlannedEntry<CandidateAsset, CandidateAssetInput>>(supplied.Count);

        foreach (var input in supplied)
        {
            var existing = aggregate.Assets.FirstOrDefault(asset => asset.AssetTypeId == input.AssetTypeId);

            entries.Add(new PlannedEntry<CandidateAsset, CandidateAssetInput>(
                existing ?? CandidateAsset.Create(profileId, input.AssetTypeId, input.OwnershipStatus),
                IsNew: existing is null,
                input));
        }

        var targetKeys = entries.Select(entry => entry.Entity.AssetTypeId).ToHashSet();
        var removeKeys = new HashSet<long>();

        if (replaceMode)
        {
            removeKeys = aggregate.Assets
                .Select(asset => asset.AssetTypeId)
                .Where(assetTypeId => !targetKeys.Contains(assetTypeId))
                .ToHashSet();
        }
        else
        {
            foreach (var assetTypeId in patch!.Remove ?? [])
            {
                if (assetTypeId <= 0)
                {
                    return ValidationFailure<PlannedCollection<CandidateAsset, CandidateAssetInput>>(
                        "Assets: a removal key must be a positive taxonomy asset type id.");
                }

                removeKeys.Add(assetTypeId);
            }
        }

        var removed = aggregate.Assets.Where(asset => removeKeys.Contains(asset.AssetTypeId)).ToList();

        if (!replaceMode)
        {
            foreach (var kept in aggregate.Assets.Where(asset => !removed.Contains(asset)))
            {
                if (!entries.Any(entry => ReferenceEquals(entry.Entity, kept)))
                {
                    entries.Add(new PlannedEntry<CandidateAsset, CandidateAssetInput>(
                        kept,
                        IsNew: false,
                        Input: null));
                }
            }
        }

        return PlanResult<PlannedCollection<CandidateAsset, CandidateAssetInput>>.Ok(
            new PlannedCollection<CandidateAsset, CandidateAssetInput>(entries, removed, IsPatched: true));
    }

    /// <summary>
    /// Plans the talent-pool consent change and the resulting discoverability value together,
    /// because discoverability is only legitimate while an active talent-pool consent exists: the
    /// consent decision and the privacy flag are one consistent decision committed in one unit of
    /// work.
    /// </summary>
    private PlanResult<TalentPoolPlan> PlanTalentPoolPrivacy(
        CandidateCredentialAssetPrivacyAggregate aggregate,
        UpdateCandidateCredentialsAssetsAndPrivacyRequest request)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (!request.TalentPoolPrivacy.IsSpecified)
        {
            return PlanResult<TalentPoolPlan>.Ok(new TalentPoolPlan(
                ConsentToStage: null,
                Withdraw: [],
                Consents: aggregate.Consents,
                Discoverability: aggregate.Profile.DiscoverabilityStatus,
                AtUtc: now,
                IsPatched: false));
        }

        var patch = request.TalentPoolPrivacy.Value;

        var talentPoolConsents = aggregate.Consents
            .Where(consent => consent.Purpose == CandidateConsentPurpose.TalentPoolDiscovery)
            .ToList();

        CandidateConsent? consentToStage = null;
        var withdraw = new List<CandidateConsent>();
        var consentIsActiveAfterPatch = HasActiveTalentPoolConsent(aggregate.Consents, now);

        if (patch is null)
        {
            // Explicit withdrawal: searchability returns to the approved default. History is
            // preserved because the records are mutated, never deleted.
            withdraw.AddRange(talentPoolConsents.Where(consent => consent.Status == CandidateConsentStatus.Granted));
            consentIsActiveAfterPatch = false;
        }
        else
        {
            if (patch.GrantTalentPoolConsent == true)
            {
                var noticeVersion = patch.NoticeVersion!.Trim();

                if (patch.ConsentExpiresAt.HasValue)
                {
                    if (patch.ConsentExpiresAt.Value.Kind == DateTimeKind.Local)
                    {
                        return ValidationFailure<TalentPoolPlan>(
                            "TalentPoolPrivacy: ConsentExpiresAt must be UTC.");
                    }

                    if (patch.ConsentExpiresAt.Value <= now)
                    {
                        return ValidationFailure<TalentPoolPlan>(
                            "TalentPoolPrivacy: ConsentExpiresAt must be in the future.");
                    }
                }

                var existing = talentPoolConsents.FirstOrDefault(consent =>
                    string.Equals(consent.NoticeVersion, noticeVersion, StringComparison.OrdinalIgnoreCase));

                if (existing is null)
                {
                    consentToStage = CandidateConsent.Create(
                        aggregate.Profile.Id,
                        CandidateConsentPurpose.TalentPoolDiscovery,
                        noticeVersion,
                        ConsentSource,
                        patch.ConsentExpiresAt);
                }
                else if (patch.ConsentExpiresAt.HasValue)
                {
                    existing.SetExpiry(patch.ConsentExpiresAt);
                }

                consentIsActiveAfterPatch = true;
            }
            else if (patch.GrantTalentPoolConsent == false)
            {
                withdraw.AddRange(
                    talentPoolConsents.Where(consent => consent.Status == CandidateConsentStatus.Granted));
                consentIsActiveAfterPatch = false;
            }
        }

        // Requesting searchability is only accepted while an active talent-pool consent exists, so
        // discoverability can never be granted implicitly by a patch that omits the consent.
        var requested = patch?.Discoverability;

        if (requested == CandidateDiscoverability.SearchableVerifiedEmployers && !consentIsActiveAfterPatch)
        {
            return PlanResult<TalentPoolPlan>.Fail(
                UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.TalentPoolConsentRequired,
                "Talent-pool discovery consent must be active before the profile can be searchable by verified employers.");
        }

        CandidateDiscoverability target;

        if (requested.HasValue)
        {
            target = requested.Value;
        }
        else if (patch?.GrantTalentPoolConsent == true &&
                 consentIsActiveAfterPatch &&
                 aggregate.Profile.DiscoverabilityStatus != CandidateDiscoverability.Private)
        {
            // The consent grant is the candidate's explicit opt-in, so searchability follows it -
            // unless the candidate has explicitly chosen to stay private.
            target = CandidateDiscoverability.SearchableVerifiedEmployers;
        }
        else if (!consentIsActiveAfterPatch &&
                 aggregate.Profile.DiscoverabilityStatus == CandidateDiscoverability.SearchableVerifiedEmployers)
        {
            // Fail closed: without an active consent the candidate can never remain searchable.
            target = CandidateDiscoverability.AppliedJobsOnly;
        }
        else
        {
            target = aggregate.Profile.DiscoverabilityStatus;
        }

        // The consent records as they will be after the patch, so the returned view describes the
        // same state the single save commits. Existing records keep their identity (auditable
        // history) and only a newly granted record is appended.
        var resultingConsents = new List<CandidateConsent>(aggregate.Consents.Count + 1);

        foreach (var consent in aggregate.Consents)
        {
            if (consentToStage is not null &&
                consent.Purpose == CandidateConsentPurpose.TalentPoolDiscovery &&
                string.Equals(consent.NoticeVersion, consentToStage.NoticeVersion, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            resultingConsents.Add(consent);
        }

        if (consentToStage is not null)
        {
            resultingConsents.Add(consentToStage);
        }

        return PlanResult<TalentPoolPlan>.Ok(new TalentPoolPlan(
            ConsentToStage: consentToStage,
            Withdraw: withdraw,
            Consents: resultingConsents,
            Discoverability: target,
            AtUtc: now,
            IsPatched: true));
    }

    /// <summary>
    /// True when at least one granted, unexpired talent-pool consent exists. An expiry in the past
    /// always wins over a granted status, so a lapsed consent is never treated as active.
    /// </summary>
    private static bool HasActiveTalentPoolConsent(IReadOnlyList<CandidateConsent> consents, DateTime atUtc) =>
        consents.Any(consent =>
            consent.Purpose == CandidateConsentPurpose.TalentPoolDiscovery &&
            consent.Status == CandidateConsentStatus.Granted &&
            (!consent.GrantedAt.HasValue || consent.GrantedAt.Value <= atUtc) &&
            (!consent.ExpiresAt.HasValue || consent.ExpiresAt.Value > atUtc));

    // ---------- Apply ----------

    private async Task ApplyAsync(
        CandidateProfile profile,
        PrivacyPlan plan,
        List<string> appliedSections,
        CancellationToken cancellationToken)
    {
        if (plan.Credentials.IsPatched)
        {
            await ApplyCredentialsAsync(plan.Credentials, cancellationToken);
            appliedSections.Add("Credentials");
        }

        if (plan.Assets.IsPatched)
        {
            await ApplyAssetsAsync(plan.Assets, cancellationToken);
            appliedSections.Add("Assets");
        }

        if (plan.Privacy.IsPatched)
        {
            await ApplyTalentPoolPrivacyAsync(profile, plan.Privacy, cancellationToken);
            appliedSections.Add("TalentPoolPrivacy");
        }
    }

    private async Task ApplyCredentialsAsync(
        PlannedCollection<CandidateCredential, CandidateCredentialInput> planned,
        CancellationToken cancellationToken)
    {
        foreach (var removed in planned.Removed)
        {
            await repository.RemoveCredentialAsync(removed, cancellationToken);
        }

        foreach (var entry in planned.Entries.Where(item => !item.IsNew && item.Input is not null))
        {
            // The credential's own id is the merge key, so the supplied descriptive values are
            // applied to the existing record. The protected credential number and the verification
            // status are never touched here.
            entry.Entity.SetIssuer(entry.Input!.Issuer);
            entry.Entity.SetDates(entry.Input!.IssueDate, entry.Input!.ExpiryDate);
        }

        foreach (var entry in planned.Entries.Where(item => item.IsNew))
        {
            await repository.AddCredentialAsync(entry.Entity, cancellationToken);
        }
    }

    private async Task ApplyAssetsAsync(
        PlannedCollection<CandidateAsset, CandidateAssetInput> planned,
        CancellationToken cancellationToken)
    {
        foreach (var removed in planned.Removed)
        {
            await repository.RemoveAssetAsync(removed, cancellationToken);
        }

        foreach (var entry in planned.Entries.Where(item => !item.IsNew && item.Input is not null))
        {
            // The taxonomy asset type id is the merge key, so only the ownership status is edited.
            entry.Entity.SetOwnershipStatus(entry.Input!.OwnershipStatus);
        }

        foreach (var entry in planned.Entries.Where(item => item.IsNew))
        {
            await repository.AddAssetAsync(entry.Entity, cancellationToken);
        }
    }

    private async Task ApplyTalentPoolPrivacyAsync(
        CandidateProfile profile,
        TalentPoolPlan plan,
        CancellationToken cancellationToken)
    {
        if (plan.ConsentToStage is not null)
        {
            await repository.AddConsentAsync(plan.ConsentToStage, cancellationToken);

            // The grant timestamp is the same instant used to evaluate consent expiry, so the
            // consent can never be granted already lapsed.
            plan.ConsentToStage.Grant(plan.AtUtc);
        }

        foreach (var consent in plan.Withdraw)
        {
            consent.Withdraw(plan.AtUtc);
        }

        // Discoverability is written through the canonical profile behaviour, so the consent
        // decision and the privacy flag are committed together in the same unit of work. No
        // commercial, subscription or entitlement state is consulted here.
        if (profile.DiscoverabilityStatus != plan.Discoverability)
        {
            profile.SetDiscoverability(plan.Discoverability);
        }
    }

    // ---------- Projection ----------

    /// <summary>
    /// Projects the resulting state into the same ordered read views the profile query slice
    /// publishes, so the write and read responses cannot drift apart. Sections that were not patched
    /// report their unchanged records.
    /// </summary>
    private static CandidateCredentialsAssetsAndPrivacyView ToView(
        CandidateProfile profile,
        PrivacyPlan plan) =>
        new(
            ProfileId: profile.Id,
            DiscoverabilityStatus: plan.Privacy.Discoverability,
            VisibilityStatus: profile.VisibilityStatus,
            Credentials: plan.Credentials.Entries
                .Select(entry => entry.Entity)
                .OrderBy(credential => credential.CredentialTypeId)
                .ThenBy(credential => credential.IssueDate ?? DateOnly.MinValue)
                .ThenBy(credential => credential.Id)
                .Select(credential => new CandidateCredentialView(
                    credential.Id,
                    credential.CredentialTypeId,
                    credential.Issuer,
                    credential.IssueDate,
                    credential.ExpiryDate,
                    IsExpired: credential.IsExpired(DateOnly.FromDateTime(plan.Privacy.AtUtc)),
                    HasProtectedCredentialNumber: credential.CredentialNumberHash is not null,
                    VerificationStatus: credential.VerificationStatus))
                .ToList(),
            Assets: plan.Assets.Entries
                .Select(entry => entry.Entity)
                .OrderBy(asset => asset.AssetTypeId)
                .ThenBy(asset => asset.Id)
                .Select(asset => new CandidateAssetView(
                    asset.Id,
                    asset.AssetTypeId,
                    asset.OwnershipStatus,
                    asset.VerificationStatus))
                .ToList(),
            Consents: plan.Privacy.Consents
                .OrderBy(consent => consent.Purpose)
                .ThenBy(consent => consent.NoticeVersion, StringComparer.Ordinal)
                .Select(consent => new CandidateConsentView(
                    consent.Purpose,
                    consent.NoticeVersion,
                    consent.Status,
                    consent.GrantedAt,
                    consent.WithdrawnAt,
                    consent.ExpiresAt))
                .ToList());

    // ---------- Helpers ----------

    private UpdateCandidateCredentialsAssetsAndPrivacyResult Reject(string message, string? correlationId)
    {
        logger.LogWarning(
            "UpdateCandidateCredentialsAssetsAndPrivacy rejected: {Reason} correlation {CorrelationId}",
            message,
            correlationId ?? "-");

        return UpdateCandidateCredentialsAssetsAndPrivacyResult.Fail(
            UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed,
            message);
    }

    private static bool IsAcceptableCorrelationId(string? correlationId)
    {
        if (string.IsNullOrEmpty(correlationId))
            return true;

        if (correlationId.Length > MaxCorrelationIdLength)
            return false;

        return !correlationId.Any(char.IsControl);
    }

    /// <summary>
    /// Logs a stable, non-reversible short reference for a user account id instead of the raw id.
    /// </summary>
    private static string MaskGuid(Guid value) => value.ToString("N")[..8] + "…";

    private static PlanResult<PlannedCollection<TEntity, TInput>> Unchanged<TEntity, TInput>(
        IReadOnlyList<TEntity> entities)
        where TInput : class =>
        PlanResult<PlannedCollection<TEntity, TInput>>.Ok(
            new PlannedCollection<TEntity, TInput>(
                entities
                    .Select(entity => new PlannedEntry<TEntity, TInput>(entity, IsNew: false, Input: null))
                    .ToList(),
                [],
                IsPatched: false));

    private static PlanResult<T> ValidationFailure<T>(string message) =>
        PlanResult<T>.Fail(UpdateCandidateCredentialsAssetsAndPrivacyErrorCodes.ValidationFailed, message);

    private readonly record struct PlanResult<T>(T? Value, string? ErrorCode, string? ErrorMessage)
    {
        public bool IsSuccess => ErrorCode is null;

        public static PlanResult<T> Ok(T value) => new(value, null, null);

        public static PlanResult<T> Fail(string errorCode, string errorMessage) =>
            new(default, errorCode, errorMessage);
    }

    private sealed record PlannedEntry<TEntity, TInput>(TEntity Entity, bool IsNew, TInput? Input);

    private sealed record PlannedCollection<TEntity, TInput>(
        IReadOnlyList<PlannedEntry<TEntity, TInput>> Entries,
        IReadOnlyList<TEntity> Removed,
        bool IsPatched);

    private sealed record TalentPoolPlan(
        CandidateConsent? ConsentToStage,
        IReadOnlyList<CandidateConsent> Withdraw,
        IReadOnlyList<CandidateConsent> Consents,
        CandidateDiscoverability Discoverability,
        DateTime AtUtc,
        bool IsPatched);

    private sealed record PrivacyPlan(
        PlannedCollection<CandidateCredential, CandidateCredentialInput> Credentials,
        PlannedCollection<CandidateAsset, CandidateAssetInput> Assets,
        TalentPoolPlan Privacy);
}
