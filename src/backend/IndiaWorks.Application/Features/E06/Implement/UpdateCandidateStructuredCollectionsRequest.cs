namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// One occupation the candidate declares, addressed by its canonical taxonomy role and optional
/// specialisation. The merge key is exactly that pair, which is also the model's own uniqueness
/// key (<c>UX_CandidateOccupations_Profile_Role_NoSpec</c> /
/// <c>UX_CandidateOccupations_Profile_Role_Spec</c>), so no parallel identity concept is added.
/// </summary>
/// <param name="RoleId">Canonical E03 taxonomy role id.</param>
/// <param name="SpecialisationId">Optional canonical E03 specialisation id.</param>
/// <param name="ExperienceMonths">Experience in this occupation, in months.</param>
/// <param name="IsCurrent">Whether the candidate currently works in this occupation.</param>
/// <param name="IsPrimary">
/// Whether this is the candidate's primary occupation. At most one occupation may be primary.
/// </param>
public sealed record CandidateOccupationInput(
    long RoleId,
    long? SpecialisationId = null,
    int ExperienceMonths = 0,
    bool IsCurrent = false,
    bool IsPrimary = false);

/// <summary>
/// The merge key of an occupation: the canonical taxonomy role plus optional specialisation, which
/// is exactly the pair the model's own uniqueness indexes are defined on.
/// </summary>
/// <param name="RoleId">Canonical E03 taxonomy role id.</param>
/// <param name="SpecialisationId">
/// Optional canonical E03 specialisation id; <c>null</c> addresses the record with no
/// specialisation.
/// </param>
public sealed record CandidateOccupationKey(long RoleId, long? SpecialisationId = null);

/// <summary>
/// One structured education record. The merge key is the education level code plus the optional
/// course code, so re-submitting the same qualification updates it instead of duplicating it.
/// </summary>
/// <param name="EducationLevelCode">Normalised education level code.</param>
/// <param name="CourseCode">Optional course code; part of the merge key.</param>
/// <param name="FieldOfStudy">Optional field of study.</param>
/// <param name="Institution">Optional institution name.</param>
/// <param name="CompletionYear">Optional completion year.</param>
/// <param name="IsHighest">
/// Whether this is the candidate's highest completed education. At most one record may be highest.
/// </param>
public sealed record CandidateEducationInput(
    string EducationLevelCode,
    string? CourseCode = null,
    string? FieldOfStudy = null,
    string? Institution = null,
    int? CompletionYear = null,
    bool IsHighest = false);

/// <summary>The merge key of an education record: level code plus optional course code.</summary>
/// <param name="EducationLevelCode">Normalised education level code.</param>
/// <param name="CourseCode">Optional course code; <c>null</c> addresses the record with none.</param>
public sealed record CandidateEducationKey(string EducationLevelCode, string? CourseCode = null);

/// <summary>
/// One skill the candidate declares, referencing the canonical E03 taxonomy skill. The merge key
/// is the taxonomy skill id, matching <c>UX_CandidateSkills_Profile_Skill</c>.
/// </summary>
/// <param name="SkillId">Canonical E03 taxonomy skill id.</param>
/// <param name="Proficiency">Optional normalised proficiency code.</param>
/// <param name="ExperienceMonths">Experience with this skill, in months.</param>
/// <param name="LastUsedDate">Optional date the skill was last used.</param>
public sealed record CandidateSkillInput(
    long SkillId,
    string? Proficiency = null,
    int ExperienceMonths = 0,
    DateOnly? LastUsedDate = null);

/// <summary>
/// One declared language with independent speaking/reading/writing levels. The merge key is the
/// language code, matching <c>UX_CandidateLanguages_Profile_Language</c>.
/// </summary>
/// <param name="LanguageCode">Normalised language code.</param>
/// <param name="SpeakingLevel">Optional normalised speaking level.</param>
/// <param name="ReadingLevel">Optional normalised reading level.</param>
/// <param name="WritingLevel">Optional normalised writing level.</param>
public sealed record CandidateLanguageInput(
    string LanguageCode,
    string? SpeakingLevel = null,
    string? ReadingLevel = null,
    string? WritingLevel = null);

/// <summary>
/// A whole-collection patch for one structured candidate-profile collection.
///
/// Progressive onboarding needs both editing styles, and they are mutually exclusive on purpose:
/// <see cref="Replace"/> defines the exact resulting set, while <see cref="Upsert"/> +
/// <see cref="Remove"/> merge individual records into the existing set. Supplying both in one
/// request is rejected because the result would be ambiguous.
///
/// Verification status is never carried here: it is owned by the verification workflow and must
/// not be settable by a candidate self-service patch.
/// </summary>
/// <typeparam name="TItem">The input record type for the collection.</typeparam>
/// <typeparam name="TKey">The merge key type for the collection.</typeparam>
/// <param name="Replace">
/// The exact set the collection must end up as. <c>Set(null)</c> clears the collection; an empty
/// list also clears it, because "replace with nothing" is a deliberate empty set.
/// </param>
/// <param name="Upsert">Records to create or update, matched on the collection's merge key.</param>
/// <param name="Remove">Merge keys of existing records to remove.</param>
public sealed record CandidateCollectionPatch<TItem, TKey>(
    IReadOnlyList<TItem>? Replace = null,
    IReadOnlyList<TItem>? Upsert = null,
    IReadOnlyList<TKey>? Remove = null)
    where TItem : class;

/// <summary>
/// Request to patch the structured collections of the authenticated candidate's own progressive
/// profile: occupations, education, skills and languages.
///
/// Every collection is optional and independent, so the candidate can edit one family at a time.
/// Credentials, assets, consent and discoverability are owned by their own stories and are
/// deliberately not part of this contract.
/// </summary>
/// <param name="CallerUserAccountId">
/// Authenticated user account id of the caller. Ownership of the addressed profile is always
/// proven against this value on the server, so a caller can never patch another candidate.
/// </param>
/// <param name="CandidateProfileId">
/// Optional explicit profile id. When omitted the caller's own profile is resolved from
/// <paramref name="CallerUserAccountId"/>.
/// </param>
/// <param name="Occupations">Occupation collection patch; <c>Set(null)</c> clears all occupations.</param>
/// <param name="Educations">Education collection patch; <c>Set(null)</c> clears all education records.</param>
/// <param name="Skills">Skill collection patch; <c>Set(null)</c> clears all skills.</param>
/// <param name="Languages">Language collection patch; <c>Set(null)</c> clears all languages.</param>
/// <param name="CorrelationId">Optional caller-supplied correlation id for tracing.</param>
public sealed record UpdateCandidateStructuredCollectionsRequest(
    Guid CallerUserAccountId,
    Guid? CandidateProfileId = null,
    PatchValue<CandidateCollectionPatch<CandidateOccupationInput, CandidateOccupationKey>> Occupations = default,
    PatchValue<CandidateCollectionPatch<CandidateEducationInput, CandidateEducationKey>> Educations = default,
    PatchValue<CandidateCollectionPatch<CandidateSkillInput, long>> Skills = default,
    PatchValue<CandidateCollectionPatch<CandidateLanguageInput, string>> Languages = default,
    string? CorrelationId = null);

