using IndiaWorks.Domain.E06;

namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// The candidate's own basics and preferences after a successful patch. A product-facing read
/// model: it never carries an EF entity, and it reuses the progressive-profile views already
/// published by the profile query slice so the two stories cannot drift apart.
/// </summary>
/// <param name="ProfileId">Candidate profile id.</param>
/// <param name="DisplayName">Display name after the patch, or <c>null</c> when cleared.</param>
/// <param name="ProfileStatus">Canonical profile lifecycle status.</param>
/// <param name="VisibilityStatus">Canonical profile visibility status.</param>
/// <param name="DiscoverabilityStatus">
/// Canonical talent-pool discoverability. Reported as data only: this slice never changes it and
/// no commercial or entitlement state can override it.
/// </param>
/// <param name="WorkPreference">Work preferences after the patch, or <c>null</c> when none exist.</param>
/// <param name="LocationPreferences">
/// Location preferences after the patch, ordered by priority (1 is highest). The default location
/// is the single entry whose <c>IsCurrentLocation</c> is true; it is not duplicated as a separate
/// field so there is exactly one representation of that fact.
/// </param>
public sealed record CandidateBasicsView(
    Guid ProfileId,
    string? DisplayName,
    CandidateProfileStatus ProfileStatus,
    CandidateVisibilityStatus VisibilityStatus,
    CandidateDiscoverability DiscoverabilityStatus,
    CandidateWorkPreferenceView? WorkPreference,
    IReadOnlyList<CandidateLocationPreferenceView> LocationPreferences);

/// <summary>
/// Result of patching the candidate's own basics and preferences.
///
/// A failure result never carries profile data, so a rejected or unauthorised patch cannot leak
/// candidate information to the caller.
/// </summary>
public sealed record UpdateCandidateBasicsAndPreferencesResult(
    bool IsSuccess,
    CandidateBasicsView? Profile,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static UpdateCandidateBasicsAndPreferencesResult Ok(CandidateBasicsView profile) =>
        new(true, profile);

    public static UpdateCandidateBasicsAndPreferencesResult Fail(string errorCode, string errorMessage) =>
        new(false, null, errorCode, errorMessage);
}
