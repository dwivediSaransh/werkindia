using IndiaWorks.Domain.E06;

namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// The tracked state needed to patch a candidate's structured profile collections: the profile
/// header plus its occupations, education records, skills and languages.
///
/// This is a write aggregate, so it deliberately exposes the tracked domain entities. The
/// application service mutates them through domain behaviour only and then commits once; EF
/// entities are never returned to a transport layer.
/// </summary>
/// <param name="Profile">The tracked profile header, used to prove ownership.</param>
/// <param name="Occupations">All tracked occupations of the profile.</param>
/// <param name="Educations">All tracked education records of the profile.</param>
/// <param name="Skills">All tracked skills of the profile.</param>
/// <param name="Languages">All tracked languages of the profile.</param>
public sealed record CandidateStructuredCollectionsAggregate(
    CandidateProfile Profile,
    IReadOnlyList<CandidateOccupation> Occupations,
    IReadOnlyList<CandidateEducation> Educations,
    IReadOnlyList<CandidateSkill> Skills,
    IReadOnlyList<CandidateLanguage> Languages);

/// <summary>
/// Write port for a candidate's own occupations, education, skills and languages.
///
/// The port is intentionally narrow: it can only reach the candidate's own profile and those four
/// collections. Work preferences, location preferences, credentials, assets, consent and
/// discoverability are owned by other stories (IW8-123, IW8-125) and are not reachable from here,
/// so this slice cannot widen its own scope by accident.
///
/// The taxonomy existence checks are bounded existence queries, so an unknown role, specialisation
/// or skill is rejected with a stable validation code instead of surfacing a foreign key failure.
/// </summary>
public interface ICandidateStructuredCollectionsWriteRepository
{
    /// <summary>
    /// Loads the tracked profile owned by the supplied user account together with its structured
    /// collections. Returns <c>null</c> when the account has no profile.
    /// </summary>
    Task<CandidateStructuredCollectionsAggregate?> GetByUserAccountIdAsync(
        Guid userAccountId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads a single tracked profile by id together with its structured collections. Returns
    /// <c>null</c> when no such profile exists; the caller must prove ownership before mutating
    /// anything.
    /// </summary>
    Task<CandidateStructuredCollectionsAggregate?> GetByIdAsync(
        Guid candidateProfileId,
        CancellationToken cancellationToken = default);

    /// <summary>True when the supplied canonical E03 taxonomy role exists.</summary>
    Task<bool> RoleExistsAsync(long roleId, CancellationToken cancellationToken = default);

    /// <summary>
    /// True when the supplied canonical E03 specialisation exists and belongs to the supplied role,
    /// so a specialisation can never be attached to an unrelated role.
    /// </summary>
    Task<bool> SpecialisationBelongsToRoleAsync(
        long specialisationId,
        long roleId,
        CancellationToken cancellationToken = default);

    /// <summary>True when the supplied canonical E03 taxonomy skill exists.</summary>
    Task<bool> SkillExistsAsync(long skillId, CancellationToken cancellationToken = default);

    /// <summary>Stages a new occupation for the candidate profile.</summary>
    Task AddOccupationAsync(CandidateOccupation occupation, CancellationToken cancellationToken = default);

    /// <summary>Stages removal of an occupation.</summary>
    Task RemoveOccupationAsync(CandidateOccupation occupation, CancellationToken cancellationToken = default);

    /// <summary>Stages a new education record for the candidate profile.</summary>
    Task AddEducationAsync(CandidateEducation education, CancellationToken cancellationToken = default);

    /// <summary>Stages removal of an education record.</summary>
    Task RemoveEducationAsync(CandidateEducation education, CancellationToken cancellationToken = default);

    /// <summary>Stages a new skill for the candidate profile.</summary>
    Task AddSkillAsync(CandidateSkill skill, CancellationToken cancellationToken = default);

    /// <summary>Stages removal of a skill.</summary>
    Task RemoveSkillAsync(CandidateSkill skill, CancellationToken cancellationToken = default);

    /// <summary>Stages a new language for the candidate profile.</summary>
    Task AddLanguageAsync(CandidateLanguage language, CancellationToken cancellationToken = default);

    /// <summary>Stages removal of a language.</summary>
    Task RemoveLanguageAsync(CandidateLanguage language, CancellationToken cancellationToken = default);

    /// <summary>
    /// Commits every staged change in one transaction. Called exactly once per successful patch so
    /// a partially applied edit is never observable.
    /// </summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
