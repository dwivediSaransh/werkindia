namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// Stable machine-readable error codes for the candidate occupations/education/skills/languages
/// update service.
///
/// Transport layers map these codes without re-deriving them, and the vocabulary reuses the
/// platform codes already published by the profile query and basics-patch slices
/// (<c>VALIDATION_FAILED</c>, <c>FORBIDDEN</c>, <c>CANDIDATE_PROFILE_NOT_FOUND</c>) plus
/// reference-lookup codes in the same style as <c>GEOGRAPHY_NOT_FOUND</c>.
/// </summary>
public static class UpdateCandidateStructuredCollectionsErrorCodes
{
    /// <summary>The patch was rejected because an input or domain invariant was not satisfied.</summary>
    public const string ValidationFailed = "VALIDATION_FAILED";

    /// <summary>The addressed candidate profile is not owned by the authenticated account.</summary>
    public const string Forbidden = "FORBIDDEN";

    /// <summary>The authenticated account has no candidate profile to patch.</summary>
    public const string CandidateProfileNotFound = "CANDIDATE_PROFILE_NOT_FOUND";

    /// <summary>An occupation references a taxonomy role that does not exist.</summary>
    public const string RoleNotFound = "ROLE_NOT_FOUND";

    /// <summary>An occupation references a taxonomy specialisation that does not exist.</summary>
    public const string SpecialisationNotFound = "SPECIALISATION_NOT_FOUND";

    /// <summary>A skill references a taxonomy skill that does not exist.</summary>
    public const string SkillNotFound = "SKILL_NOT_FOUND";

    /// <summary>
    /// The patch would leave more than one primary occupation. Exactly one occupation may be
    /// primary, which the <c>UX_CandidateOccupations_Profile_Primary</c> filtered unique index
    /// also enforces; this code makes the rejection a stable product result instead of a
    /// constraint violation.
    /// </summary>
    public const string PrimaryOccupationConflict = "PRIMARY_OCCUPATION_CONFLICT";

    /// <summary>
    /// The patch would leave more than one highest education record, which the
    /// <c>UX_CandidateEducations_Profile_Highest</c> filtered unique index also enforces.
    /// </summary>
    public const string HighestEducationConflict = "HIGHEST_EDUCATION_CONFLICT";
}
