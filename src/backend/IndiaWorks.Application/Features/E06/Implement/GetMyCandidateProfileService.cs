using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// Returns the authenticated candidate's own progressive profile together with its completion
/// score and the recommended fields that are still missing.
///
/// The read is strictly self-scoped: ownership of the resolved profile is proven against the
/// caller's user account id before any payload is produced, so this service can never be used
/// to read another candidate's profile. Candidate privacy (consent and discoverability) is
/// reported as data; it is never bypassed or overridden by commercial/entitlement state.
///
/// The service is read-only and returns DTO views, never EF entities, and it logs no contact,
/// identity, credential or token material.
/// </summary>
public sealed class GetMyCandidateProfileService(
    ICandidateProfileQueryRepository profileQueryRepository,
    ILogger<GetMyCandidateProfileService> logger,
    TimeProvider timeProvider)
{
    /// <summary>Upper bound for an accepted correlation id, so log input stays bounded.</summary>
    public const int MaxCorrelationIdLength = 100;

    public async Task<GetMyCandidateProfileResult> GetAsync(
        GetMyCandidateProfileRequest request,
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

        // 2. Load only the records this use case needs: the caller's own profile snapshot.
        var profile = request.CandidateProfileId.HasValue
            ? await profileQueryRepository.GetByIdAsync(request.CandidateProfileId.Value, cancellationToken)
            : await profileQueryRepository.GetByUserAccountIdAsync(request.CallerUserAccountId, cancellationToken);

        if (profile is null)
        {
            logger.LogWarning(
                "GetMyCandidateProfile: no candidate profile found for caller {CallerRef} correlation {CorrelationId}",
                MaskGuid(request.CallerUserAccountId),
                request.CorrelationId ?? "-");

            return GetMyCandidateProfileResult.Fail(
                GetMyCandidateProfileErrorCodes.CandidateProfileNotFound,
                "No candidate profile exists for the authenticated account.");
        }

        // 3. Authorize ownership before building any payload. A profile addressed by id that is
        //    not owned by the caller is denied without returning candidate data.
        if (profile.UserAccountId != request.CallerUserAccountId)
        {
            logger.LogWarning(
                "GetMyCandidateProfile: caller {CallerRef} denied access to profile {ProfileId} correlation {CorrelationId}",
                MaskGuid(request.CallerUserAccountId),
                profile.ProfileId,
                request.CorrelationId ?? "-");

            return GetMyCandidateProfileResult.Fail(
                GetMyCandidateProfileErrorCodes.Forbidden,
                "The candidate profile is not owned by the authenticated account.");
        }

        // 4. Project the snapshot into deterministic, ordered product views.
        var asOfUtc = timeProvider.GetUtcNow().UtcDateTime;
        var view = ToView(profile, asOfUtc);

        // 5. Derive completion score and missing recommended fields from the same snapshot.
        var missingFields = CandidateProfileCompletionPolicy.MissingFields(profile, asOfUtc);
        var completionScore = CandidateProfileCompletionPolicy.CompletionScore(profile, asOfUtc);

        logger.LogInformation(
            "GetMyCandidateProfile succeeded for profile {ProfileId} completion {CompletionScore} missing {MissingCount} elapsed {ElapsedMs}ms correlation {CorrelationId}",
            profile.ProfileId,
            completionScore,
            missingFields.Count,
            Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds,
            request.CorrelationId ?? "-");

        return GetMyCandidateProfileResult.Ok(view, completionScore, missingFields);
    }

    private GetMyCandidateProfileResult Reject(string message, string? correlationId)
    {
        logger.LogWarning(
            "GetMyCandidateProfile rejected: {Reason} correlation {CorrelationId}",
            message,
            correlationId ?? "-");

        return GetMyCandidateProfileResult.Fail(
            GetMyCandidateProfileErrorCodes.ValidationFailed,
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

    private static CandidateProfileView ToView(CandidateProfileSnapshot profile, DateTime asOfUtc) =>
        new(
            ProfileId: profile.ProfileId,
            DisplayName: profile.DisplayName,
            ProfileStatus: profile.ProfileStatus,
            VisibilityStatus: profile.VisibilityStatus,
            DiscoverabilityStatus: profile.DiscoverabilityStatus,
            CreatedAt: profile.CreatedAt,
            Occupations: profile.Occupations
                .OrderByDescending(occupation => occupation.IsPrimary)
                .ThenBy(occupation => occupation.RoleId)
                .ThenBy(occupation => occupation.Id)
                .Select(occupation => new CandidateOccupationView(
                    occupation.Id,
                    occupation.RoleId,
                    occupation.SpecialisationId,
                    occupation.IsPrimary,
                    occupation.IsCurrent,
                    occupation.ExperienceMonths,
                    occupation.VerificationStatus))
                .ToList(),
            WorkPreference: profile.WorkPreference is null
                ? null
                : new CandidateWorkPreferenceView(
                    profile.WorkPreference.PreferredEngagementModes,
                    profile.WorkPreference.PreferredWorkModes,
                    profile.WorkPreference.PreferredShiftTypeCodes,
                    profile.WorkPreference.ExpectedMonthlyMin,
                    profile.WorkPreference.ExpectedMonthlyMax,
                    profile.WorkPreference.NoticePeriodDays,
                    profile.WorkPreference.AvailableFrom,
                    profile.WorkPreference.WillingToRelocate),
            LocationPreferences: profile.LocationPreferences
                .OrderBy(preference => preference.Priority)
                .ThenBy(preference => preference.GeographyId)
                .Select(preference => new CandidateLocationPreferenceView(
                    preference.Id,
                    preference.GeographyId,
                    preference.RadiusKm,
                    preference.Priority,
                    preference.IsCurrentLocation,
                    preference.WillingToRelocateHere))
                .ToList(),
            Educations: profile.Educations
                .OrderByDescending(education => education.IsHighest)
                .ThenByDescending(education => education.CompletionYear ?? int.MinValue)
                .ThenBy(education => education.EducationLevelCode, StringComparer.Ordinal)
                .ThenBy(education => education.Id)
                .Select(education => new CandidateEducationView(
                    education.Id,
                    education.EducationLevelCode,
                    education.CourseCode,
                    education.FieldOfStudy,
                    education.Institution,
                    education.CompletionYear,
                    education.IsHighest,
                    education.VerificationStatus))
                .ToList(),
            Skills: profile.Skills
                .OrderBy(skill => skill.SkillId)
                .ThenBy(skill => skill.Id)
                .Select(skill => new CandidateSkillView(
                    skill.Id,
                    skill.SkillId,
                    skill.Proficiency,
                    skill.ExperienceMonths,
                    skill.LastUsedDate,
                    skill.VerificationStatus))
                .ToList(),
            Languages: profile.Languages
                .OrderBy(language => language.LanguageCode, StringComparer.Ordinal)
                .ThenBy(language => language.Id)
                .Select(language => new CandidateLanguageView(
                    language.Id,
                    language.LanguageCode,
                    language.SpeakingLevel,
                    language.ReadingLevel,
                    language.WritingLevel))
                .ToList(),
            // Only the presence of a protected credential number is exposed; the hash, encrypted
            // value and masked display never leave persistence.
            Credentials: profile.Credentials
                .OrderBy(credential => credential.CredentialTypeId)
                .ThenBy(credential => credential.IssueDate ?? DateOnly.MinValue)
                .ThenBy(credential => credential.Id)
                .Select(credential => new CandidateCredentialView(
                    credential.Id,
                    credential.CredentialTypeId,
                    credential.Issuer,
                    credential.IssueDate,
                    credential.ExpiryDate,
                    IsExpired: credential.ExpiryDate.HasValue && credential.ExpiryDate.Value < DateOnly.FromDateTime(asOfUtc),
                    HasProtectedCredentialNumber: credential.HasProtectedCredentialNumber,
                    VerificationStatus: credential.VerificationStatus))
                .ToList(),
            Assets: profile.Assets
                .OrderBy(asset => asset.AssetTypeId)
                .ThenBy(asset => asset.Id)
                .Select(asset => new CandidateAssetView(
                    asset.Id,
                    asset.AssetTypeId,
                    asset.OwnershipStatus,
                    asset.VerificationStatus))
                .ToList(),
            Consents: profile.Consents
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

    /// <summary>
    /// Logs a stable, non-reversible short reference for a user account id instead of the raw id.
    /// </summary>
    private static string MaskGuid(Guid value) => value.ToString("N")[..8] + "…";
}
