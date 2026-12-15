using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// One occupation of the candidate's progressive profile. Reuses the canonical
/// taxonomy role/specialisation ids and the E02 verification lifecycle.
/// </summary>
public sealed record CandidateOccupationView(
    Guid Id,
    long RoleId,
    long? SpecialisationId,
    bool IsPrimary,
    bool IsCurrent,
    int ExperienceMonths,
    VerificationStatus VerificationStatus);

/// <summary>One structured education record of the candidate's progressive profile.</summary>
public sealed record CandidateEducationView(
    Guid Id,
    string EducationLevelCode,
    string? CourseCode,
    string? FieldOfStudy,
    string? Institution,
    int? CompletionYear,
    bool IsHighest,
    VerificationStatus VerificationStatus);

/// <summary>
/// One skill of the candidate's progressive profile. The skill is referenced by its
/// canonical taxonomy id; no free-text or credential material is carried.
/// </summary>
public sealed record CandidateSkillView(
    Guid Id,
    long SkillId,
    string? Proficiency,
    int ExperienceMonths,
    DateOnly? LastUsedDate,
    VerificationStatus VerificationStatus);

/// <summary>One declared language with independent speaking/reading/writing levels.</summary>
public sealed record CandidateLanguageView(
    Guid Id,
    string LanguageCode,
    string? SpeakingLevel,
    string? ReadingLevel,
    string? WritingLevel);

/// <summary>
/// One credential of the candidate's progressive profile. Deliberately exposes only
/// whether a protected credential number is stored: the encrypted value, hash and masked
/// display are never part of a read projection.
/// </summary>
public sealed record CandidateCredentialView(
    Guid Id,
    long CredentialTypeId,
    string? Issuer,
    DateOnly? IssueDate,
    DateOnly? ExpiryDate,
    bool IsExpired,
    bool HasProtectedCredentialNumber,
    VerificationStatus VerificationStatus);

/// <summary>One asset the candidate owns, has access to, or rents.</summary>
public sealed record CandidateAssetView(
    Guid Id,
    long AssetTypeId,
    AssetOwnershipStatus OwnershipStatus,
    VerificationStatus VerificationStatus);

/// <summary>
/// The candidate's work preferences, reusing the canonical E05 engagement modes and the
/// E06 work modes rather than parallel preference concepts.
/// </summary>
public sealed record CandidateWorkPreferenceView(
    IReadOnlyList<EngagementMode> PreferredEngagementModes,
    IReadOnlyList<WorkMode> PreferredWorkModes,
    IReadOnlyList<string> PreferredShiftTypeCodes,
    decimal? ExpectedMonthlyMin,
    decimal? ExpectedMonthlyMax,
    int? NoticePeriodDays,
    DateOnly? AvailableFrom,
    bool? WillingToRelocate);

/// <summary>
/// One preferred work location, ordered by priority where 1 is the highest priority.
/// </summary>
public sealed record CandidateLocationPreferenceView(
    Guid Id,
    Guid GeographyId,
    decimal? RadiusKm,
    int Priority,
    bool IsCurrentLocation,
    bool? WillingToRelocateHere);

/// <summary>
/// One purpose-scoped consent fact. Consent is a candidate privacy decision and is
/// reported independently of any commercial or entitlement state.
/// </summary>
public sealed record CandidateConsentView(
    CandidateConsentPurpose Purpose,
    string NoticeVersion,
    CandidateConsentStatus Status,
    DateTime? GrantedAt,
    DateTime? WithdrawnAt,
    DateTime? ExpiresAt);

/// <summary>
/// A single recommended profile field that the candidate has not yet supplied.
/// <see cref="FieldCode"/> is a stable machine-readable identifier.
/// </summary>
public sealed record MissingRecommendedField(
    string FieldCode,
    string Label,
    string? ActionHint = null);

/// <summary>
/// The candidate's own progressive profile returned to the product.
/// Contains no raw contact, identity or credential material.
/// </summary>
public sealed record CandidateProfileView(
    Guid ProfileId,
    string? DisplayName,
    CandidateProfileStatus ProfileStatus,
    CandidateVisibilityStatus VisibilityStatus,
    CandidateDiscoverability DiscoverabilityStatus,
    DateTime CreatedAt,
    IReadOnlyList<CandidateOccupationView> Occupations,
    CandidateWorkPreferenceView? WorkPreference,
    IReadOnlyList<CandidateLocationPreferenceView> LocationPreferences,
    IReadOnlyList<CandidateEducationView> Educations,
    IReadOnlyList<CandidateSkillView> Skills,
    IReadOnlyList<CandidateLanguageView> Languages,
    IReadOnlyList<CandidateCredentialView> Credentials,
    IReadOnlyList<CandidateAssetView> Assets,
    IReadOnlyList<CandidateConsentView> Consents);
