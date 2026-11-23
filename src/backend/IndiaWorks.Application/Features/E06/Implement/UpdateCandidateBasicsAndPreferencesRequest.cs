using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// The candidate's work preferences as a whole, replacing the existing record in one unit of
/// work. Every field is optional, so an empty instance is a valid "clear all preferences"
/// instruction and a partially supplied instance is a valid progressive-onboarding step.
///
/// The types reuse the canonical contracts (<see cref="EngagementMode"/> from E05, the E06
/// <see cref="WorkMode"/> and normalised shift-type codes) instead of introducing parallel
/// preference concepts.
/// </summary>
/// <param name="PreferredEngagementModes">Engagement modes the candidate accepts.</param>
/// <param name="PreferredWorkModes">Work modes the candidate accepts.</param>
/// <param name="PreferredShiftTypeCodes">Normalised shift-type codes the candidate accepts.</param>
/// <param name="ExpectedMonthlyMin">Expected monthly salary lower bound.</param>
/// <param name="ExpectedMonthlyMax">Expected monthly salary upper bound.</param>
/// <param name="NoticePeriodDays">Notice period the candidate must serve.</param>
/// <param name="AvailableFrom">Date the candidate can start.</param>
/// <param name="WillingToRelocate">Relocation intent, or <c>null</c> when the candidate has not stated one.</param>
public sealed record CandidateWorkPreferencesPatch(
    IReadOnlyList<EngagementMode>? PreferredEngagementModes = null,
    IReadOnlyList<WorkMode>? PreferredWorkModes = null,
    IReadOnlyList<string>? PreferredShiftTypeCodes = null,
    decimal? ExpectedMonthlyMin = null,
    decimal? ExpectedMonthlyMax = null,
    int? NoticePeriodDays = null,
    DateOnly? AvailableFrom = null,
    bool? WillingToRelocate = null);

/// <summary>
/// The candidate's default (current) work location.
///
/// The default location is the existing <see cref="CandidateLocationPreference"/> row flagged as
/// the current location; no parallel "default location" concept is introduced. At most one
/// preference per profile carries that flag, which the
/// <c>UX_CandidateLocationPreferences_Profile_Current</c> filtered unique index already enforces.
/// </summary>
/// <param name="GeographyId">Canonical E03 geography node for the default location.</param>
/// <param name="RadiusKm">Optional search radius around the geography.</param>
/// <param name="WillingToRelocateHere">Optional relocation intent for this place.</param>
public sealed record CandidateDefaultLocationPatch(
    Guid GeographyId,
    decimal? RadiusKm = null,
    bool? WillingToRelocateHere = null);

/// <summary>
/// Request to patch a candidate's own basics and preferences: display name, default location,
/// work preferences and relocation intent.
///
/// Every patch field is optional and independent, so the candidate can complete a single field
/// without supplying a full profile. Occupations, education, skills, languages, credentials,
/// assets, consent and discoverability are owned by their own stories and are deliberately not
/// part of this contract.
/// </summary>
/// <param name="CallerUserAccountId">
/// Authenticated user account id of the caller. Ownership of the addressed profile is always
/// proven against this value on the server, so a caller can never patch another candidate.
/// </param>
/// <param name="CandidateProfileId">
/// Optional explicit profile id. When omitted the caller's own profile is resolved from
/// <paramref name="CallerUserAccountId"/>.
/// </param>
/// <param name="DisplayName">New display name; <c>Set(null)</c> clears it.</param>
/// <param name="WorkPreferences">Replacement work-preference record; <c>Set(null)</c> clears it.</param>
/// <param name="WillingToRelocate">
/// Relocation intent. Applied after <paramref name="WorkPreferences"/> so an explicit relocation
/// patch wins within the same unit of work. Creates the work-preference record when the candidate
/// has none yet, so relocation is patchable without any other preference data.
/// </param>
/// <param name="DefaultLocation">
/// Default location. <c>Set(patch)</c> promotes that geography to the candidate's current
/// location; <c>Set(null)</c> clears the current-location flag entirely.
/// </param>
/// <param name="CorrelationId">Optional caller-supplied correlation id for tracing.</param>
public sealed record UpdateCandidateBasicsAndPreferencesRequest(
    Guid CallerUserAccountId,
    Guid? CandidateProfileId = null,
    PatchValue<string?> DisplayName = default,
    PatchValue<CandidateWorkPreferencesPatch> WorkPreferences = default,
    PatchValue<bool?> WillingToRelocate = default,
    PatchValue<CandidateDefaultLocationPatch?> DefaultLocation = default,
    string? CorrelationId = null);
