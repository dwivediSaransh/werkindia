namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// Result of reading the authenticated candidate's own progressive profile.
///
/// A failure result never carries profile data, so a denied or invalid request cannot leak
/// candidate information to the caller.
/// </summary>
public sealed record GetMyCandidateProfileResult(
    bool IsSuccess,
    CandidateProfileView? Profile,
    int CompletionScore,
    IReadOnlyList<MissingRecommendedField> MissingRecommendedFields,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static GetMyCandidateProfileResult Ok(
        CandidateProfileView profile,
        int completionScore,
        IReadOnlyList<MissingRecommendedField> missingRecommendedFields) =>
        new(true, profile, completionScore, missingRecommendedFields);

    public static GetMyCandidateProfileResult Fail(string errorCode, string errorMessage) =>
        new(false, null, 0, [], errorCode, errorMessage);
}
