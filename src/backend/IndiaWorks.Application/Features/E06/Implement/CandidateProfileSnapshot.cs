using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// One row of the own-profile read snapshot: the profile header plus its child collections.
/// This is a read model, not an EF entity, so the application layer never depends on
/// persistence detail and transport layers never receive an entity.
/// </summary>
public sealed record CandidateProfileSnapshot(
    Guid ProfileId,
    Guid UserAccountId,
    string? DisplayName,
    CandidateProfileStatus ProfileStatus,
    CandidateVisibilityStatus VisibilityStatus,
    CandidateDiscoverability DiscoverabilityStatus,
    DateTime CreatedAt,
    IReadOnlyList<CandidateOccupationSnapshot> Occupations,
    CandidateWorkPreferenceSnapshot? WorkPreference,
    IReadOnlyList<CandidateLocationPreferenceSnapshot> LocationPreferences,
    IReadOnlyList<CandidateEducationSnapshot> Educations,
    IReadOnlyList<CandidateSkillSnapshot> Skills,
    IReadOnlyList<CandidateLanguageSnapshot> Languages,
    IReadOnlyList<CandidateCredentialSnapshot> Credentials,
    IReadOnlyList<CandidateAssetSnapshot> Assets,
    IReadOnlyList<CandidateConsentSnapshot> Consents);

public sealed record CandidateOccupationSnapshot(
    Guid Id,
    long RoleId,
    long? SpecialisationId,
    bool IsPrimary,
    bool IsCurrent,
    int ExperienceMonths,
    VerificationStatus VerificationStatus);

public sealed record CandidateWorkPreferenceSnapshot(
    IReadOnlyList<EngagementMode> PreferredEngagementModes,
    IReadOnlyList<WorkMode> PreferredWorkModes,
    IReadOnlyList<string> PreferredShiftTypeCodes,
    decimal? ExpectedMonthlyMin,
    decimal? ExpectedMonthlyMax,
    int? NoticePeriodDays,
    DateOnly? AvailableFrom,
    bool? WillingToRelocate);

public sealed record CandidateLocationPreferenceSnapshot(
    Guid Id,
    Guid GeographyId,
    decimal? RadiusKm,
    int Priority,
    bool IsCurrentLocation,
    bool? WillingToRelocateHere);

public sealed record CandidateEducationSnapshot(
    Guid Id,
    string EducationLevelCode,
    string? CourseCode,
    string? FieldOfStudy,
    string? Institution,
    int? CompletionYear,
    bool IsHighest,
    VerificationStatus VerificationStatus);

public sealed record CandidateSkillSnapshot(
    Guid Id,
    long SkillId,
    string? Proficiency,
    int ExperienceMonths,
    DateOnly? LastUsedDate,
    VerificationStatus VerificationStatus);

public sealed record CandidateLanguageSnapshot(
    Guid Id,
    string LanguageCode,
    string? SpeakingLevel,
    string? ReadingLevel,
    string? WritingLevel);

public sealed record CandidateCredentialSnapshot(
    Guid Id,
    long CredentialTypeId,
    string? Issuer,
    DateOnly? IssueDate,
    DateOnly? ExpiryDate,
    bool HasProtectedCredentialNumber,
    VerificationStatus VerificationStatus);

public sealed record CandidateAssetSnapshot(
    Guid Id,
    long AssetTypeId,
    AssetOwnershipStatus OwnershipStatus,
    VerificationStatus VerificationStatus);

public sealed record CandidateConsentSnapshot(
    CandidateConsentPurpose Purpose,
    string NoticeVersion,
    CandidateConsentStatus Status,
    DateTime? GrantedAt,
    DateTime? WithdrawnAt,
    DateTime? ExpiresAt);
