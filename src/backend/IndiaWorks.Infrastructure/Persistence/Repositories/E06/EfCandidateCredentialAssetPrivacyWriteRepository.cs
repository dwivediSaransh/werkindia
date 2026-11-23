using IndiaWorks.Application.Features.E06.Implement;
using IndiaWorks.Domain.E06;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Infrastructure.Persistence.Repositories.E06;

/// <summary>
/// EF Core adapter for patching a candidate's own credentials, assets and talent-pool visibility
/// consent.
///
/// The aggregate is loaded tracked so the application service can mutate it through domain
/// behaviour, and the whole patch is committed by a single <c>SaveChangesAsync</c> call, which EF
/// Core wraps in one transaction. Only the profile header and those three collections are reachable
/// from this adapter - occupations, education, skills, languages, work and location preferences
/// belong to other stories and are not loaded, so this slice cannot widen its own scope.
///
/// The taxonomy checks are bounded existence queries rather than loads, so an unknown credential or
/// asset type is rejected with a stable validation code instead of surfacing a foreign key failure.
/// Consent rows are only ever added or mutated, never removed, so the auditable consent lifecycle is
/// preserved.
/// </summary>
public sealed class EfCandidateCredentialAssetPrivacyWriteRepository(AppDbContext dbContext)
    : ICandidateCredentialAssetPrivacyWriteRepository
{
    public async Task<CandidateCredentialAssetPrivacyAggregate?> GetByUserAccountIdAsync(
        Guid userAccountId,
        CancellationToken cancellationToken = default)
    {
        if (userAccountId == Guid.Empty)
            return null;

        var profile = await dbContext.CandidateProfiles
            .FirstOrDefaultAsync(x => x.UserAccountId == userAccountId, cancellationToken);

        return profile is null ? null : await BuildAggregateAsync(profile, cancellationToken);
    }

    public async Task<CandidateCredentialAssetPrivacyAggregate?> GetByIdAsync(
        Guid candidateProfileId,
        CancellationToken cancellationToken = default)
    {
        if (candidateProfileId == Guid.Empty)
            return null;

        var profile = await dbContext.CandidateProfiles
            .FirstOrDefaultAsync(x => x.Id == candidateProfileId, cancellationToken);

        return profile is null ? null : await BuildAggregateAsync(profile, cancellationToken);
    }

    public Task<bool> CredentialTypeExistsAsync(
        long credentialTypeId,
        CancellationToken cancellationToken = default)
    {
        if (credentialTypeId <= 0)
            return Task.FromResult(false);

        return dbContext.CredentialTypes
            .AsNoTracking()
            .AnyAsync(x => x.Id == credentialTypeId, cancellationToken);
    }

    public Task<bool> AssetTypeExistsAsync(long assetTypeId, CancellationToken cancellationToken = default)
    {
        if (assetTypeId <= 0)
            return Task.FromResult(false);

        return dbContext.AssetTypes
            .AsNoTracking()
            .AnyAsync(x => x.Id == assetTypeId, cancellationToken);
    }

    public async Task AddCredentialAsync(
        CandidateCredential credential,
        CancellationToken cancellationToken = default)
    {
        await dbContext.CandidateCredentials.AddAsync(credential, cancellationToken);
    }

    public Task RemoveCredentialAsync(
        CandidateCredential credential,
        CancellationToken cancellationToken = default)
    {
        dbContext.CandidateCredentials.Remove(credential);
        return Task.CompletedTask;
    }

    public async Task AddAssetAsync(CandidateAsset asset, CancellationToken cancellationToken = default)
    {
        await dbContext.CandidateAssets.AddAsync(asset, cancellationToken);
    }

    public Task RemoveAssetAsync(CandidateAsset asset, CancellationToken cancellationToken = default)
    {
        dbContext.CandidateAssets.Remove(asset);
        return Task.CompletedTask;
    }

    public async Task AddConsentAsync(CandidateConsent consent, CancellationToken cancellationToken = default)
    {
        await dbContext.CandidateConsents.AddAsync(consent, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);

    private async Task<CandidateCredentialAssetPrivacyAggregate> BuildAggregateAsync(
        CandidateProfile profile,
        CancellationToken cancellationToken)
    {
        var profileId = profile.Id;

        // Three bounded queries (one per collection) rather than a joined query, which avoids both a
        // cartesian explosion and the N+1 pattern lazy loading would produce.
        var credentials = await dbContext.CandidateCredentials
            .Where(x => x.CandidateProfileId == profileId)
            .ToListAsync(cancellationToken);

        var assets = await dbContext.CandidateAssets
            .Where(x => x.CandidateProfileId == profileId)
            .ToListAsync(cancellationToken);

        var consents = await dbContext.CandidateConsents
            .Where(x => x.CandidateProfileId == profileId)
            .ToListAsync(cancellationToken);

        return new CandidateCredentialAssetPrivacyAggregate(profile, credentials, assets, consents);
    }
}
