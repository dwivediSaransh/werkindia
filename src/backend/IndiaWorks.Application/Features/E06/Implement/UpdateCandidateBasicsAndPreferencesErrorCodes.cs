namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// Stable machine-readable error codes for the update candidate basics and preferences service.
/// Transport layers map these codes to GraphQL/REST errors without re-deriving them, and the
/// codes reuse the platform vocabulary already published by the profile query slice.
/// </summary>
public static class UpdateCandidateBasicsAndPreferencesErrorCodes
{
    /// <summary>The patch was rejected because an input or domain invariant was not satisfied.</summary>
    public const string ValidationFailed = "VALIDATION_FAILED";

    /// <summary>The addressed candidate profile is not owned by the authenticated account.</summary>
    public const string Forbidden = "FORBIDDEN";

    /// <summary>The authenticated account has no candidate profile to patch.</summary>
    public const string CandidateProfileNotFound = "CANDIDATE_PROFILE_NOT_FOUND";

    /// <summary>The default location references a geography that does not exist.</summary>
    public const string GeographyNotFound = "GEOGRAPHY_NOT_FOUND";
}
