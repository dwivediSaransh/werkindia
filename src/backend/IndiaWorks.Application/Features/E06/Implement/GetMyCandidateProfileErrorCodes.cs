namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// Stable machine-readable error codes for the own candidate profile query service.
/// Transport layers map these codes to GraphQL/REST errors without re-deriving them.
/// </summary>
public static class GetMyCandidateProfileErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Forbidden = "FORBIDDEN";
    public const string CandidateProfileNotFound = "CANDIDATE_PROFILE_NOT_FOUND";
}
