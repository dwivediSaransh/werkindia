using IndiaWorks.Application.Features.E06.Implement;
using IndiaWorks.Domain.E06;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E06;

/// <summary>
/// EF Core adapter for patching a candidate's own occupations, education, skills and languages.
///
/// The aggregate is loaded tracked so the application service can mutate it through domain
/// behaviour, and the whole patch is committed by a single <c>SaveChangesAsync</c> call, which EF
/// Core wraps in one transaction. Only the profile header and those four collections are reachable
/// from this adapter - work and location preferences, credentials, assets and consent belong to
/// other stories and are not loaded, so this slice cannot widen its own scope.
///
/// The taxonomy checks are bounded existence queries rather than loads, so an unknown role,
/// specialisation or skill is rejected with a stable validation code instead of surfacing a foreign
/// key failure. The specialisation check also proves the specialisation belongs to the supplied
/// role, so a specialisation can never be attached to an unrelated role.
/// </summary>
public sealed class EfCandidateStructuredCollectionsWriteRepository(AppDbContext dbContext)
    : ICandidateStructuredCollectionsWriteRepository
{
    public async Task<CandidateStructuredCollectionsAggregate?> GetByUserAccountIdAsync(
        Guid userAccountId,
        CancellationToken cancellationToken = default)
    {
        if (userAccountId == Guid.Empty)
            return null;

        var profile = await dbContext.CandidateProfiles
            .FirstOrDefaultAsync(x => x.UserAccountId == userAccountId, cancellationToken);

        return profile is null ? null : await BuildAggregateAsync(profile, cancellationToken);
    }

    public async Task<CandidateStructuredCollectionsAggregate?> GetByIdAsync(
        Guid candidateProfileId,
        CancellationToken cancellationToken = default)
    {
        if (candidateProfileId == Guid.Empty)
            return null;

        var profile = await dbContext.CandidateProfiles
            .FirstOrDefaultAsync(x => x.Id == candidateProfileId, cancellationToken);

        return profile is null ? null : await BuildAggregateAsync(profile, cancellationToken);
    }

    public Task<bool> RoleExistsAsync(long roleId, CancellationToken cancellationToken = default)
    {
        if (roleId <= 0)
            return Task.FromResult(false);

        return dbContext.Roles
            .AsNoTracking()
            .AnyAsync(x => x.Id == roleId, cancellationToken);
    }

    public Task<bool> SpecialisationBelongsToRoleAsync(
        long specialisationId,
        long roleId,
        CancellationToken cancellationToken = default)
    {
        if (specialisationId <= 0 || roleId <= 0)
            return Task.FromResult(false);

        return dbContext.Specialisations
            .AsNoTracking()
            .AnyAsync(x => x.Id == specialisationId && x.RoleId == roleId, cancellationToken);
    }

    public Task<bool> SkillExistsAsync(long skillId, CancellationToken cancellationToken = default)
    {
        if (skillId <= 0)
            return Task.FromResult(false);

        return dbContext.Skills
            .AsNoTracking()
            .AnyAsync(x => x.Id == skillId, cancellationToken);
    }

    public async Task AddOccupationAsync(
        CandidateOccupation occupation,
        CancellationToken cancellationToken = default)
    {
        await dbContext.CandidateOccupations.AddAsync(occupation, cancellationToken);
    }

    public Task RemoveOccupationAsync(
        CandidateOccupation occupation,
        CancellationToken cancellationToken = default)
    {
        dbContext.CandidateOccupations.Remove(occupation);
        return Task.CompletedTask;
    }

    public async Task AddEducationAsync(
        CandidateEducation education,
        CancellationToken cancellationToken = default)
    {
        await dbContext.CandidateEducations.AddAsync(education, cancellationToken);
    }

    public Task RemoveEducationAsync(
        CandidateEducation education,
        CancellationToken cancellationToken = default)
    {
        dbContext.CandidateEducations.Remove(education);
        return Task.CompletedTask;
    }

    public async Task AddSkillAsync(CandidateSkill skill, CancellationToken cancellationToken = default)
    {
        await dbContext.CandidateSkills.AddAsync(skill, cancellationToken);
    }

    public Task RemoveSkillAsync(CandidateSkill skill, CancellationToken cancellationToken = default)
    {
        dbContext.CandidateSkills.Remove(skill);
        return Task.CompletedTask;
    }

    public async Task AddLanguageAsync(
        CandidateLanguage language,
        CancellationToken cancellationToken = default)
    {
        await dbContext.CandidateLanguages.AddAsync(language, cancellationToken);
    }

    public Task RemoveLanguageAsync(
        CandidateLanguage language,
        CancellationToken cancellationToken = default)
    {
        dbContext.CandidateLanguages.Remove(language);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);

    private async Task<CandidateStructuredCollectionsAggregate> BuildAggregateAsync(
        CandidateProfile profile,
        CancellationToken cancellationToken)
    {
        var profileId = profile.Id;

        // Four bounded queries (one per collection) rather than a joined query, which avoids both a
        // cartesian explosion and the N+1 pattern lazy loading would produce.
        var occupations = await dbContext.CandidateOccupations
            .Where(x => x.CandidateProfileId == profileId)
            .ToListAsync(cancellationToken);

        var educations = await dbContext.CandidateEducations
            .Where(x => x.CandidateProfileId == profileId)
            .ToListAsync(cancellationToken);

        var skills = await dbContext.CandidateSkills
            .Where(x => x.CandidateProfileId == profileId)
            .ToListAsync(cancellationToken);

        var languages = await dbContext.CandidateLanguages
            .Where(x => x.CandidateProfileId == profileId)
            .ToListAsync(cancellationToken);

        return new CandidateStructuredCollectionsAggregate(profile, occupations, educations, skills, languages);
    }
}
