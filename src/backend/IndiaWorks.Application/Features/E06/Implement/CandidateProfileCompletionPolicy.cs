using IndiaWorks.Domain.E06;

namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// Deterministic, auditable completion scoring for a candidate's own progressive profile.
///
/// The score is the percentage of a fixed, ordered set of recommended fields that the
/// candidate has actually supplied. Because the recommended set is fixed and every
/// time-dependent rule is evaluated against an explicit instant, the same profile at the
/// same instant always produces the same score and the same missing-field list.
///
/// Completion is advisory only. It improves matching but must never become a universal
/// application gate, so nothing in this policy blocks an operation.
/// </summary>
public static class CandidateProfileCompletionPolicy
{
    /// <summary>Stable machine-readable codes for the recommended profile fields.</summary>
    public const string DisplayName = "DISPLAY_NAME";
    public const string PrimaryOccupation = "PRIMARY_OCCUPATION";
    public const string WorkPreference = "WORK_PREFERENCE";
    public const string LocationPreference = "LOCATION_PREFERENCE";
    public const string Education = "EDUCATION";
    public const string Skill = "SKILL";
    public const string Language = "LANGUAGE";
    public const string Credential = "CREDENTIAL";
    public const string Asset = "ASSET";
    public const string ApplicationProcessingConsent = "APPLICATION_PROCESSING_CONSENT";

    /// <summary>
    /// Canonical order of the recommended fields. The missing-field list and the score are
    /// both derived from this single definition so they can never drift apart.
    /// </summary>
    public static readonly IReadOnlyList<(string FieldCode, string Label, string ActionHint)> RecommendedFields =
    [
        (DisplayName, "Display name", "Add a display name so employers can recognise you."),
        (PrimaryOccupation, "Primary occupation", "Select the role you mainly work in."),
        (WorkPreference, "Work preferences", "Record the engagement and work modes you accept."),
        (LocationPreference, "Preferred work location", "Add at least one preferred work location."),
        (Education, "Education", "Add your highest completed education."),
        (Skill, "Skills", "Add at least one skill."),
        (Language, "Languages", "Add at least one language you speak."),
        (Credential, "Credentials", "Add any professional credential you hold."),
        (Asset, "Assets", "Record the equipment you own or can access."),
        (ApplicationProcessingConsent, "Application processing consent", "Grant consent for application processing.")
    ];

    /// <summary>
    /// Returns the stable field codes the candidate has not supplied yet, in canonical order.
    /// </summary>
    /// <param name="profile">The candidate's own profile snapshot.</param>
    /// <param name="asOfUtc">Instant used to evaluate consent expiry, so the result is reproducible.</param>
    public static IReadOnlyList<MissingRecommendedField> MissingFields(
        CandidateProfileSnapshot profile,
        DateTime asOfUtc)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var satisfied = SatisfiedFields(profile, asOfUtc);

        return RecommendedFields
            .Where(field => !satisfied.Contains(field.FieldCode))
            .Select(field => new MissingRecommendedField(field.FieldCode, field.Label, field.ActionHint))
            .ToList();
    }

    /// <summary>
    /// Returns the completion score as a whole percentage (0-100) of the recommended fields
    /// that are present. The value is rounded to the nearest whole percent, and a fully
    /// populated profile scores exactly 100.
    /// </summary>
    /// <param name="profile">The candidate's own profile snapshot.</param>
    /// <param name="asOfUtc">Instant used to evaluate consent expiry, so the result is reproducible.</param>
    public static int CompletionScore(CandidateProfileSnapshot profile, DateTime asOfUtc)
    {
        ArgumentNullException.ThrowIfNull(profile);

        var satisfiedCount = SatisfiedFields(profile, asOfUtc).Count;
        var total = RecommendedFields.Count;

        return (int)Math.Round(satisfiedCount * 100d / total, MidpointRounding.AwayFromZero);
    }

    private static HashSet<string> SatisfiedFields(CandidateProfileSnapshot profile, DateTime asOfUtc)
    {
        var satisfied = new HashSet<string>(StringComparer.Ordinal);

        if (!string.IsNullOrWhiteSpace(profile.DisplayName))
            satisfied.Add(DisplayName);

        if (profile.Occupations.Any(occupation => occupation.IsPrimary))
            satisfied.Add(PrimaryOccupation);

        if (profile.WorkPreference is not null && HasDeclaredWorkPreference(profile.WorkPreference))
            satisfied.Add(WorkPreference);

        if (profile.LocationPreferences.Count > 0)
            satisfied.Add(LocationPreference);

        if (profile.Educations.Count > 0)
            satisfied.Add(Education);

        if (profile.Skills.Count > 0)
            satisfied.Add(Skill);

        if (profile.Languages.Count > 0)
            satisfied.Add(Language);

        if (profile.Credentials.Count > 0)
            satisfied.Add(Credential);

        if (profile.Assets.Count > 0)
            satisfied.Add(Asset);

        // Only a granted, unexpired consent for the required purpose counts, so a withdrawn or
        // lapsed consent is never reported as satisfied.
        if (profile.Consents.Any(consent => IsActiveApplicationConsent(consent, asOfUtc)))
            satisfied.Add(ApplicationProcessingConsent);

        return satisfied;
    }

    private static bool IsActiveApplicationConsent(CandidateConsentSnapshot consent, DateTime asOfUtc)
    {
        if (consent.Purpose != CandidateConsentPurpose.JobApplicationProcessing)
            return false;

        if (consent.Status != CandidateConsentStatus.Granted)
            return false;

        if (consent.GrantedAt.HasValue && consent.GrantedAt.Value > asOfUtc)
            return false;

        return !consent.ExpiresAt.HasValue || consent.ExpiresAt.Value > asOfUtc;
    }

    /// <summary>
    /// A work-preference row that exists but declares nothing is not "supplied": the candidate
    /// must have expressed at least one preference for the field to count.
    /// </summary>
    private static bool HasDeclaredWorkPreference(CandidateWorkPreferenceSnapshot preference) =>
        preference.PreferredEngagementModes.Count > 0 ||
        preference.PreferredWorkModes.Count > 0 ||
        preference.PreferredShiftTypeCodes.Count > 0 ||
        preference.ExpectedMonthlyMin.HasValue ||
        preference.ExpectedMonthlyMax.HasValue ||
        preference.NoticePeriodDays.HasValue ||
        preference.AvailableFrom.HasValue ||
        preference.WillingToRelocate.HasValue;
}
