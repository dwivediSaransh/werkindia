using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E06;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E06;

/// <summary>
/// Applies the full migration chain, including IW8-118_CandidateCredentialAsset, to an
/// empty SQL Server database and then exercises the story's product constraints against
/// the real database engine.
/// </summary>
[Collection(E06DatabaseCollection.Name)]
public sealed class CandidateCredentialAssetConstraintTests
{
    private readonly E06DatabaseFixture _fixture;

    public CandidateCredentialAssetConstraintTests(E06DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    private async Task<AppDbContext> CreateMigratedContextAsync()
    {
        return await _fixture.GetCleanContextAsync();
    }

    private static async Task<(CandidateProfile Profile, CredentialType CredentialType, AssetType AssetType)> SeedAsync(AppDbContext context)
    {
        var version = TaxonomyVersion.Create("1.0.0", DateTime.UtcNow, TaxonomyVersionStatus.Active);
        context.TaxonomyVersions.Add(version);
        await context.SaveChangesAsync();

        var credentialType = CredentialType.Create("RN-LICENSE", "Registered Nurse Licence", version.Id);
        context.CredentialTypes.Add(credentialType);

        var assetType = AssetType.Create("TWO-WHEELER", "Two Wheeler", version.Id);
        context.AssetTypes.Add(assetType);
        await context.SaveChangesAsync();

        var account = UserAccount.Create($"candidate-{Guid.NewGuid():N}");
        context.UserAccounts.Add(account);
        await context.SaveChangesAsync();

        var profile = CandidateProfile.Create(account.Id);
        context.CandidateProfiles.Add(profile);
        await context.SaveChangesAsync();

        return (profile, credentialType, assetType);
    }

    [Fact]
    public async Task CleanSqlServer_MigrationApplies_And_CredentialAndAssetPersist()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, credentialType, assetType) = await SeedAsync(context);

            context.CandidateCredentials.Add(CandidateCredential.Create(
                profile.Id,
                credentialType.Id,
                issuer: "State Nursing Council",
                issueDate: new DateOnly(2018, 6, 1),
                expiryDate: new DateOnly(2028, 5, 31),
                verificationStatus: VerificationStatus.Verified));

            context.CandidateAssets.Add(CandidateAsset.Create(
                profile.Id, assetType.Id, AssetOwnershipStatus.Owned, VerificationStatus.Verified));

            await context.SaveChangesAsync();

            var credential = await context.CandidateCredentials
                .AsNoTracking()
                .SingleAsync(c => c.CandidateProfileId == profile.Id);
            Assert.Equal(credentialType.Id, credential.CredentialTypeId);
            Assert.Equal("State Nursing Council", credential.Issuer);
            Assert.Equal(new DateOnly(2018, 6, 1), credential.IssueDate);
            Assert.Equal(new DateOnly(2028, 5, 31), credential.ExpiryDate);
            Assert.Equal(VerificationStatus.Verified, credential.VerificationStatus);
            Assert.NotNull(credential.VerifiedAt);
            Assert.False(credential.IsExpired(new DateOnly(2026, 1, 1)));

            var asset = await context.CandidateAssets
                .AsNoTracking()
                .SingleAsync(a => a.CandidateProfileId == profile.Id);
            Assert.Equal(assetType.Id, asset.AssetTypeId);
            Assert.Equal(AssetOwnershipStatus.Owned, asset.OwnershipStatus);
            Assert.True(asset.IsOwned);
            Assert.Equal(VerificationStatus.Verified, asset.VerificationStatus);
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_PersistsProtectedCredentialNumberWithoutPlaintext()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, credentialType, _) = await SeedAsync(context);

            var credential = CandidateCredential.Create(profile.Id, credentialType.Id);
            var hash = new byte[32];
            hash[0] = 7;
            credential.SetProtectedNumber(hash, new byte[] { 4, 5, 6 }, "XXXX1234");
            context.CandidateCredentials.Add(credential);
            await context.SaveChangesAsync();

            var stored = await context.CandidateCredentials
                .AsNoTracking()
                .SingleAsync(c => c.Id == credential.Id);

            Assert.Equal(hash, stored.CredentialNumberHash);
            Assert.Equal(new byte[] { 4, 5, 6 }, stored.CredentialNumberEncrypted);
            Assert.Equal("XXXX1234", stored.MaskedDisplay);
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsDuplicateCredentialNumberHashForSameType()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, credentialType, _) = await SeedAsync(context);
            var hash = new byte[32];
            hash[1] = 3;

            var first = CandidateCredential.Create(profile.Id, credentialType.Id);
            first.SetProtectedNumber(hash);
            context.CandidateCredentials.Add(first);
            await context.SaveChangesAsync();

            var second = CandidateCredential.Create(profile.Id, credentialType.Id);
            second.SetProtectedNumber(hash);
            context.CandidateCredentials.Add(second);

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_AllowsMultipleCredentialsWithoutNumberHash()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, credentialType, _) = await SeedAsync(context);

            context.CandidateCredentials.Add(CandidateCredential.Create(profile.Id, credentialType.Id, issuer: "Authority A"));
            context.CandidateCredentials.Add(CandidateCredential.Create(profile.Id, credentialType.Id, issuer: "Authority B"));

            await context.SaveChangesAsync();

            Assert.Equal(2, await context.CandidateCredentials.CountAsync(c => c.CandidateProfileId == profile.Id));
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsDuplicateAssetTypeForSameCandidate()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, _, assetType) = await SeedAsync(context);

            context.CandidateAssets.Add(CandidateAsset.Create(profile.Id, assetType.Id, AssetOwnershipStatus.Owned));
            await context.SaveChangesAsync();

            context.CandidateAssets.Add(CandidateAsset.Create(profile.Id, assetType.Id, AssetOwnershipStatus.Rental));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsCredentialForUnknownTaxonomyCredentialType()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, _, _) = await SeedAsync(context);

            context.CandidateCredentials.Add(CandidateCredential.Create(profile.Id, credentialTypeId: 999_999));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsAssetForUnknownTaxonomyAssetType()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, _, _) = await SeedAsync(context);

            context.CandidateAssets.Add(CandidateAsset.Create(profile.Id, assetTypeId: 999_999));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_RejectsRecordsForUnknownCandidateProfile()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (_, credentialType, assetType) = await SeedAsync(context);
            var unknownProfileId = Guid.NewGuid();

            context.CandidateCredentials.Add(CandidateCredential.Create(unknownProfileId, credentialType.Id));
            context.CandidateAssets.Add(CandidateAsset.Create(unknownProfileId, assetType.Id));

            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_CascadeDeletesStoryRecordsWhenCandidateProfileIsDeleted()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, credentialType, assetType) = await SeedAsync(context);

            context.CandidateCredentials.Add(CandidateCredential.Create(profile.Id, credentialType.Id));
            context.CandidateAssets.Add(CandidateAsset.Create(profile.Id, assetType.Id));
            await context.SaveChangesAsync();

            context.CandidateProfiles.Remove(profile);
            await context.SaveChangesAsync();

            Assert.Equal(0, await context.CandidateCredentials.CountAsync(c => c.CandidateProfileId == profile.Id));
            Assert.Equal(0, await context.CandidateAssets.CountAsync(a => a.CandidateProfileId == profile.Id));
        }
        finally
        {
            await Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CleanSqlServer_KeepsTaxonomyRowsWhenCandidateRecordsAreDeleted()
    {
        await using var context = await CreateMigratedContextAsync();

        try
        {
            var (profile, credentialType, assetType) = await SeedAsync(context);

            var credential = CandidateCredential.Create(profile.Id, credentialType.Id);
            var asset = CandidateAsset.Create(profile.Id, assetType.Id);
            context.CandidateCredentials.Add(credential);
            context.CandidateAssets.Add(asset);
            await context.SaveChangesAsync();

            context.CandidateCredentials.Remove(credential);
            context.CandidateAssets.Remove(asset);
            await context.SaveChangesAsync();

            Assert.True(await context.CredentialTypes.AsNoTracking().AnyAsync(t => t.Id == credentialType.Id));
            Assert.True(await context.AssetTypes.AsNoTracking().AnyAsync(t => t.Id == assetType.Id));
        }
        finally
        {
            await Task.CompletedTask;
        }
    }
}
