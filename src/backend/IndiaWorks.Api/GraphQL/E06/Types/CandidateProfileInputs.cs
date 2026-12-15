using HotChocolate;
using IndiaWorks.Application.Features.E06.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Api.GraphQL.E06.Types;

/// <summary>
/// GraphQL input for whole-collection operations (Replace, Upsert, Remove).
/// </summary>
public sealed record CandidateCollectionPatchInput<TItem, TKey>(
    IReadOnlyList<TItem>? Replace = null,
    IReadOnlyList<TItem>? Upsert = null,
    IReadOnlyList<TKey>? Remove = null)
    where TItem : class;

/// <summary>
/// GraphQL input key for identifying an occupation in remove operations.
/// </summary>
public sealed record CandidateOccupationKeyInput(
    long RoleId,
    long? SpecialisationId = null);

/// <summary>
/// GraphQL input key for identifying an education record in remove operations.
/// </summary>
public sealed record CandidateEducationKeyInput(
    string EducationLevelCode,
    string? CourseCode = null);

/// <summary>
/// GraphQL input for candidate work preferences patch.
/// </summary>
public sealed record CandidateWorkPreferencesPatchInput(
    IReadOnlyList<EngagementMode>? PreferredEngagementModes = null,
    IReadOnlyList<WorkMode>? PreferredWorkModes = null,
    IReadOnlyList<string>? PreferredShiftTypeCodes = null,
    decimal? ExpectedMonthlyMin = null,
    decimal? ExpectedMonthlyMax = null,
    int? NoticePeriodDays = null,
    DateOnly? AvailableFrom = null,
    bool? WillingToRelocate = null);

/// <summary>
/// GraphQL input for candidate default location patch.
/// </summary>
public sealed record CandidateDefaultLocationPatchInput(
    Guid GeographyId,
    decimal? RadiusKm = null,
    bool? WillingToRelocateHere = null);

/// <summary>
/// GraphQL input for talent-pool privacy and discoverability patch.
/// </summary>
public sealed record CandidateTalentPoolPrivacyPatchInput(
    CandidateDiscoverability? Discoverability = null,
    bool? GrantTalentPoolConsent = null,
    string? NoticeVersion = null,
    DateTime? ConsentExpiresAt = null);

/// <summary>
/// Input for updating candidate basics and preferences.
/// </summary>
public sealed record UpdateCandidateBasicsAndPreferencesInput(
    Guid? CallerUserAccountId = null,
    Guid? CandidateProfileId = null,
    Optional<string?> DisplayName = default,
    Optional<CandidateWorkPreferencesPatchInput?> WorkPreferences = default,
    Optional<bool?> WillingToRelocate = default,
    Optional<CandidateDefaultLocationPatchInput?> DefaultLocation = default,
    string? CorrelationId = null);

/// <summary>
/// Input for updating candidate structured collections (occupations, education, skills, languages).
/// </summary>
public sealed record UpdateCandidateStructuredCollectionsInput(
    Guid? CallerUserAccountId = null,
    Guid? CandidateProfileId = null,
    Optional<CandidateCollectionPatchInput<CandidateOccupationInput, CandidateOccupationKeyInput>?> Occupations = default,
    Optional<CandidateCollectionPatchInput<CandidateEducationInput, CandidateEducationKeyInput>?> Educations = default,
    Optional<CandidateCollectionPatchInput<CandidateSkillInput, long>?> Skills = default,
    Optional<CandidateCollectionPatchInput<CandidateLanguageInput, string>?> Languages = default,
    string? CorrelationId = null);

/// <summary>
/// Input for updating candidate credentials, assets, and talent pool privacy.
/// </summary>
public sealed record UpdateCandidateCredentialsAssetsAndPrivacyInput(
    Guid? CallerUserAccountId = null,
    Guid? CandidateProfileId = null,
    Optional<CandidateCollectionPatchInput<CandidateCredentialInput, Guid>?> Credentials = default,
    Optional<CandidateCollectionPatchInput<CandidateAssetInput, long>?> Assets = default,
    Optional<CandidateTalentPoolPrivacyPatchInput?> TalentPoolPrivacy = default,
    string? CorrelationId = null);
