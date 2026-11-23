namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// The candidate's structured profile collections after a successful patch: occupations, education,
/// skills and languages.
///
/// A product-facing read model that never carries an EF entity, and it reuses the progressive
/// profile views already published by the profile query slice (IW8-122) so the read and write
/// stories cannot drift into two representations of the same facts.
///
/// The projections carry no raw contact, identity or credential material, and no verification
/// status is settable from this contract.
/// </summary>
/// <param name="ProfileId">Candidate profile id.</param>
/// <param name="Occupations">
/// Occupations after the patch, ordered primary first then by role/specialisation. Exactly one
/// entry may have <c>IsPrimary</c> true.
/// </param>
/// <param name="Educations">
/// Education records after the patch, ordered highest first then by completion year.
/// </param>
/// <param name="Skills">Skills after the patch, ordered by taxonomy skill id.</param>
/// <param name="Languages">Languages after the patch, ordered by language code.</param>
public sealed record CandidateStructuredCollectionsView(
    Guid ProfileId,
    IReadOnlyList<CandidateOccupationView> Occupations,
    IReadOnlyList<CandidateEducationView> Educations,
    IReadOnlyList<CandidateSkillView> Skills,
    IReadOnlyList<CandidateLanguageView> Languages);

/// <summary>
/// Result of patching the candidate's structured profile collections.
///
/// A failure result never carries profile data, so a rejected or unauthorised patch cannot leak
/// candidate information to the caller.
/// </summary>
/// <param name="IsSuccess">True only when the patch was applied and committed.</param>
/// <param name="Profile">The resulting collections, or <c>null</c> on failure.</param>
/// <param name="ErrorCode">Stable machine-readable code, or <c>null</c> on success.</param>
/// <param name="ErrorMessage">Human-readable detail, or <c>null</c> on success.</param>
public sealed record UpdateCandidateStructuredCollectionsResult(
    bool IsSuccess,
    CandidateStructuredCollectionsView? Profile,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static UpdateCandidateStructuredCollectionsResult Ok(CandidateStructuredCollectionsView profile) =>
        new(true, profile);

    public static UpdateCandidateStructuredCollectionsResult Fail(string errorCode, string errorMessage) =>
        new(false, null, errorCode, errorMessage);
}
