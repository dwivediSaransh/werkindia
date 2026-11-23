using IndiaWorks.Application.Features.E06.Implement;
using IndiaWorks.Domain.E06;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E06;

/// <summary>
/// EF Core adapter for patching a candidate's own basics and preferences.
///
/// The aggregate is loaded tracked so the application service can mutate it through domain
/// behaviour, and the whole patch is committed by a single <c>SaveChangesAsync</c> call, which EF
/// Core wraps in one transaction. Only the profile header, its single work-preference record and
/// its location preferences are reachable from this adapter - occupations, education, skills,
/// languages, credentials, assets and consent belong to other stories and are not loaded, so this
/// slice cannot widen its own scope.
///
/// The geography check is a bounded existence query rather than a load, so an unknown default
/// location is rejected with a stable validation code instead of surfacing a foreign key failure.
/// </summary>
public sealed class EfCandidateBasicsWriteRepository(AppDbContext dbContext) : ICandidateBasicsWriteRepository
{
    public async Task<CandidateBasicsAggregate?> GetByUserAccountIdAsync(
        Guid userAccountId,
        CancellationToken cancellationToken = default)
    {
        if (userAccountId == Guid.Empty)
            return null;

        var profile = await dbContext.CandidateProfiles
            .FirstOrDefaultAsync(x => x.UserAccountId == userAccountId, cancellationToken);

        return profile is null ? null : await BuildAggregateAsync(profile, cancellationToken);
    }

    public async Task<CandidateBasicsAggregate?> GetByIdAsync(
        Guid candidateProfileId,
        CancellationToken cancellationToken = default)
    {
        if (candidateProfileId == Guid.Empty)
            return null;

        var profile = await dbContext.CandidateProfiles
            .FirstOrDefaultAsync(x => x.Id == candidateProfileId, cancellationToken);

        return profile is null ? null : await BuildAggregateAsync(profile, cancellationToken);
    }

    public Task<bool> GeographyExistsAsync(Guid geographyId, CancellationToken cancellationToken = default)
    {
        if (geographyId == Guid.Empty)
            return Task.FromResult(false);

        return dbContext.Geographies
            .AsNoTracking()
            .AnyAsync(x => x.Id == geographyId, cancellationToken);
    }

    public async Task AddWorkPreferenceAsync(
        CandidateWorkPreference workPreference,
        CancellationToken cancellationToken = default)
    {
        await dbContext.CandidateWorkPreferences.AddAsync(workPreference, cancellationToken);
    }

    public Task RemoveWorkPreferenceAsync(
        CandidateWorkPreference workPreference,
        CancellationToken cancellationToken = default)
    {
        dbContext.CandidateWorkPreferences.Remove(workPreference);
        return Task.CompletedTask;
    }

    public async Task AddLocationPreferenceAsync(
        CandidateLocationPreference locationPreference,
        CancellationToken cancellationToken = default)
    {
        await dbContext.CandidateLocationPreferences.AddAsync(locationPreference, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);

    private async Task<CandidateBasicsAggregate> BuildAggregateAsync(
        CandidateProfile profile,
        CancellationToken cancellationToken)
    {
        var profileId = profile.Id;

        // At most one work-preference record exists per profile (UX_CandidateWorkPreferences_CandidateProfileId).
        var workPreference = await dbContext.CandidateWorkPreferences
            .FirstOrDefaultAsync(x => x.CandidateProfileId == profileId, cancellationToken);

        var locationPreferences = await dbContext.CandidateLocationPreferences
            .Where(x => x.CandidateProfileId == profileId)
            .ToListAsync(cancellationToken);

        return new CandidateBasicsAggregate(profile, workPreference, locationPreferences);
    }
}
