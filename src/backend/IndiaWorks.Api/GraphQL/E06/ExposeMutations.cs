using System.Security.Claims;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Api.GraphQL.E06.Types;
using IndiaWorks.Application.Features.E06.Implement;
using Microsoft.AspNetCore.Http;

namespace IndiaWorks.Api.GraphQL.E06;

/// <summary>
/// GraphQL mutations for candidate profile progressive onboarding.
/// </summary>
[ExtendObjectType(OperationTypeNames.Mutation)]
public sealed class ExposeMutations
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ExposeMutations(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    /// <summary>
    /// Patches the candidate's basics and preferences (display name, relocation, work preferences, default location).
    /// </summary>
    public async Task<UpdateCandidateBasicsAndPreferencesResult> UpdateCandidateBasicsAndPreferences(
        UpdateCandidateBasicsAndPreferencesInput input,
        [Service] UpdateCandidateBasicsAndPreferencesService service,
        CancellationToken cancellationToken = default)
    {
        var callerId = ResolveCallerUserId(input.CallerUserAccountId);
        if (callerId == Guid.Empty)
        {
            return UpdateCandidateBasicsAndPreferencesResult.Fail("FORBIDDEN", "Unauthenticated or missing caller user account identifier.");
        }

        var workPreferencesPatch = input.WorkPreferences.HasValue
            ? PatchValue<CandidateWorkPreferencesPatch>.Set(MapWorkPreferences(input.WorkPreferences.Value))
            : PatchValue<CandidateWorkPreferencesPatch>.Unspecified;

        var defaultLocationPatch = input.DefaultLocation.HasValue
            ? PatchValue<CandidateDefaultLocationPatch?>.Set(MapDefaultLocation(input.DefaultLocation.Value))
            : PatchValue<CandidateDefaultLocationPatch?>.Unspecified;

        var displayNamePatch = input.DisplayName.HasValue
            ? PatchValue<string?>.Set(input.DisplayName.Value)
            : PatchValue<string?>.Unspecified;

        var willingToRelocatePatch = input.WillingToRelocate.HasValue
            ? PatchValue<bool?>.Set(input.WillingToRelocate.Value)
            : PatchValue<bool?>.Unspecified;

        var request = new UpdateCandidateBasicsAndPreferencesRequest(
            CallerUserAccountId: callerId,
            CandidateProfileId: input.CandidateProfileId,
            DisplayName: displayNamePatch,
            WorkPreferences: workPreferencesPatch,
            WillingToRelocate: willingToRelocatePatch,
            DefaultLocation: defaultLocationPatch,
            CorrelationId: input.CorrelationId);

        return await service.UpdateAsync(request, cancellationToken);
    }

    /// <summary>
    /// Patches the candidate's structured collections (occupations, education, skills, languages).
    /// </summary>
    public async Task<UpdateCandidateStructuredCollectionsResult> UpdateCandidateStructuredCollections(
        UpdateCandidateStructuredCollectionsInput input,
        [Service] UpdateCandidateStructuredCollectionsService service,
        CancellationToken cancellationToken = default)
    {
        var callerId = ResolveCallerUserId(input.CallerUserAccountId);
        if (callerId == Guid.Empty)
        {
            return UpdateCandidateStructuredCollectionsResult.Fail("FORBIDDEN", "Unauthenticated or missing caller user account identifier.");
        }

        var occupationsPatch = input.Occupations.HasValue
            ? PatchValue<CandidateCollectionPatch<CandidateOccupationInput, CandidateOccupationKey>>.Set(
                MapCollectionPatch(input.Occupations.Value, k => new CandidateOccupationKey(k.RoleId, k.SpecialisationId)))
            : PatchValue<CandidateCollectionPatch<CandidateOccupationInput, CandidateOccupationKey>>.Unspecified;

        var educationsPatch = input.Educations.HasValue
            ? PatchValue<CandidateCollectionPatch<CandidateEducationInput, CandidateEducationKey>>.Set(
                MapCollectionPatch(input.Educations.Value, k => new CandidateEducationKey(k.EducationLevelCode, k.CourseCode)))
            : PatchValue<CandidateCollectionPatch<CandidateEducationInput, CandidateEducationKey>>.Unspecified;

        var skillsPatch = input.Skills.HasValue
            ? PatchValue<CandidateCollectionPatch<CandidateSkillInput, long>>.Set(
                MapCollectionPatch(input.Skills.Value, k => k))
            : PatchValue<CandidateCollectionPatch<CandidateSkillInput, long>>.Unspecified;

        var languagesPatch = input.Languages.HasValue
            ? PatchValue<CandidateCollectionPatch<CandidateLanguageInput, string>>.Set(
                MapCollectionPatch(input.Languages.Value, k => k))
            : PatchValue<CandidateCollectionPatch<CandidateLanguageInput, string>>.Unspecified;

        var request = new UpdateCandidateStructuredCollectionsRequest(
            CallerUserAccountId: callerId,
            CandidateProfileId: input.CandidateProfileId,
            Occupations: occupationsPatch,
            Educations: educationsPatch,
            Skills: skillsPatch,
            Languages: languagesPatch,
            CorrelationId: input.CorrelationId);

        return await service.UpdateAsync(request, cancellationToken);
    }

    /// <summary>
    /// Patches the candidate's credentials, assets, and talent pool visibility consent.
    /// </summary>
    public async Task<UpdateCandidateCredentialsAssetsAndPrivacyResult> UpdateCandidateCredentialsAssetsAndPrivacy(
        UpdateCandidateCredentialsAssetsAndPrivacyInput input,
        [Service] UpdateCandidateCredentialsAssetsAndPrivacyService service,
        CancellationToken cancellationToken = default)
    {
        var callerId = ResolveCallerUserId(input.CallerUserAccountId);
        if (callerId == Guid.Empty)
        {
            return UpdateCandidateCredentialsAssetsAndPrivacyResult.Fail("FORBIDDEN", "Unauthenticated or missing caller user account identifier.");
        }

        var credentialsPatch = input.Credentials.HasValue
            ? PatchValue<CandidateCollectionPatch<CandidateCredentialInput, Guid>>.Set(
                MapCollectionPatch(input.Credentials.Value, k => k))
            : PatchValue<CandidateCollectionPatch<CandidateCredentialInput, Guid>>.Unspecified;

        var assetsPatch = input.Assets.HasValue
            ? PatchValue<CandidateCollectionPatch<CandidateAssetInput, long>>.Set(
                MapCollectionPatch(input.Assets.Value, k => k))
            : PatchValue<CandidateCollectionPatch<CandidateAssetInput, long>>.Unspecified;

        var privacyPatch = input.TalentPoolPrivacy.HasValue
            ? PatchValue<CandidateTalentPoolPrivacyPatch>.Set(MapPrivacyPatch(input.TalentPoolPrivacy.Value))
            : PatchValue<CandidateTalentPoolPrivacyPatch>.Unspecified;

        var request = new UpdateCandidateCredentialsAssetsAndPrivacyRequest(
            CallerUserAccountId: callerId,
            CandidateProfileId: input.CandidateProfileId,
            Credentials: credentialsPatch,
            Assets: assetsPatch,
            TalentPoolPrivacy: privacyPatch,
            CorrelationId: input.CorrelationId);

        return await service.UpdateAsync(request, cancellationToken);
    }

    private Guid ResolveCallerUserId(Guid? explicitUserId)
    {
        if (explicitUserId.HasValue && explicitUserId.Value != Guid.Empty)
        {
            return explicitUserId.Value;
        }

        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext?.User?.Identity?.IsAuthenticated == true)
        {
            var claim = httpContext.User.FindFirst("sub")
                     ?? httpContext.User.FindFirst("UserId")
                     ?? httpContext.User.FindFirst(ClaimTypes.NameIdentifier);
            if (claim != null && Guid.TryParse(claim.Value, out var id))
            {
                return id;
            }
        }

        if (httpContext?.Request.Headers.TryGetValue("X-User-Id", out var headerVal) == true &&
            Guid.TryParse(headerVal.FirstOrDefault(), out var headerId))
        {
            return headerId;
        }

        return Guid.Empty;
    }

    private static CandidateWorkPreferencesPatch? MapWorkPreferences(CandidateWorkPreferencesPatchInput? input)
    {
        if (input == null) return null;
        return new CandidateWorkPreferencesPatch(
            PreferredEngagementModes: input.PreferredEngagementModes,
            PreferredWorkModes: input.PreferredWorkModes,
            PreferredShiftTypeCodes: input.PreferredShiftTypeCodes,
            ExpectedMonthlyMin: input.ExpectedMonthlyMin,
            ExpectedMonthlyMax: input.ExpectedMonthlyMax,
            NoticePeriodDays: input.NoticePeriodDays,
            AvailableFrom: input.AvailableFrom,
            WillingToRelocate: input.WillingToRelocate);
    }

    private static CandidateDefaultLocationPatch? MapDefaultLocation(CandidateDefaultLocationPatchInput? input)
    {
        if (input == null) return null;
        return new CandidateDefaultLocationPatch(
            GeographyId: input.GeographyId,
            RadiusKm: input.RadiusKm,
            WillingToRelocateHere: input.WillingToRelocateHere);
    }

    private static CandidateCollectionPatch<TItem, TKey>? MapCollectionPatch<TItem, TInKey, TKey>(
        CandidateCollectionPatchInput<TItem, TInKey>? input,
        Func<TInKey, TKey> mapKey)
        where TItem : class
    {
        if (input == null) return null;
        var removeKeys = input.Remove?.Select(mapKey).ToList();
        return new CandidateCollectionPatch<TItem, TKey>(
            Replace: input.Replace,
            Upsert: input.Upsert,
            Remove: removeKeys);
    }

    private static CandidateTalentPoolPrivacyPatch? MapPrivacyPatch(CandidateTalentPoolPrivacyPatchInput? input)
    {
        if (input == null) return null;
        return new CandidateTalentPoolPrivacyPatch(
            Discoverability: input.Discoverability,
            GrantTalentPoolConsent: input.GrantTalentPoolConsent,
            NoticeVersion: input.NoticeVersion,
            ConsentExpiresAt: input.ConsentExpiresAt);
    }
}