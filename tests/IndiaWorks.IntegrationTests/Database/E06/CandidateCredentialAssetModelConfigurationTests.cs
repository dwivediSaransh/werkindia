using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E06;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E06;

public sealed class CandidateCredentialAssetModelConfigurationTests
{
    private readonly AppDbContext _context;

    public CandidateCredentialAssetModelConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=Test_Metadata_Only;TrustServerCertificate=True;")
            .Options;

        _context = new AppDbContext(options);
    }

    [Fact]
    public void CandidateCredential_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateCredential));
        Assert.NotNull(entityType);

        Assert.Equal("CandidateCredentials", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(CandidateCredential.Id), primaryKey.Properties.Single().Name);

        var candidateProfileId = entityType.FindProperty(nameof(CandidateCredential.CandidateProfileId));
        Assert.NotNull(candidateProfileId);
        Assert.False(candidateProfileId.IsNullable);

        var credentialTypeId = entityType.FindProperty(nameof(CandidateCredential.CredentialTypeId));
        Assert.NotNull(credentialTypeId);
        Assert.False(credentialTypeId.IsNullable);

        var issuer = entityType.FindProperty(nameof(CandidateCredential.Issuer));
        Assert.NotNull(issuer);
        Assert.True(issuer.IsNullable);
        Assert.Equal(200, issuer.GetMaxLength());

        var credentialNumberHash = entityType.FindProperty(nameof(CandidateCredential.CredentialNumberHash));
        Assert.NotNull(credentialNumberHash);
        Assert.True(credentialNumberHash.IsNullable);
        Assert.Equal(32, credentialNumberHash.GetMaxLength());

        var maskedDisplay = entityType.FindProperty(nameof(CandidateCredential.MaskedDisplay));
        Assert.NotNull(maskedDisplay);
        Assert.True(maskedDisplay.IsNullable);
        Assert.Equal(50, maskedDisplay.GetMaxLength());

        var issueDate = entityType.FindProperty(nameof(CandidateCredential.IssueDate));
        Assert.NotNull(issueDate);
        Assert.True(issueDate.IsNullable);

        var expiryDate = entityType.FindProperty(nameof(CandidateCredential.ExpiryDate));
        Assert.NotNull(expiryDate);
        Assert.True(expiryDate.IsNullable);

        var verificationStatus = entityType.FindProperty(nameof(CandidateCredential.VerificationStatus));
        Assert.NotNull(verificationStatus);
        Assert.False(verificationStatus.IsNullable);
        Assert.Equal(30, verificationStatus.GetMaxLength());

        var createdAt = entityType.FindProperty(nameof(CandidateCredential.CreatedAt));
        Assert.NotNull(createdAt);
        Assert.False(createdAt.IsNullable);
    }

    [Fact]
    public void CandidateCredential_ExposesNoRawCredentialNumberColumn()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateCredential));
        Assert.NotNull(entityType);

        var propertyNames = entityType.GetProperties().Select(p => p.Name).ToArray();

        // Only the protected trio may carry the credential number; never a plaintext column.
        Assert.Contains(nameof(CandidateCredential.CredentialNumberEncrypted), propertyNames);
        Assert.Contains(nameof(CandidateCredential.CredentialNumberHash), propertyNames);
        Assert.Contains(nameof(CandidateCredential.MaskedDisplay), propertyNames);
        Assert.DoesNotContain("CredentialNumber", propertyNames);
        Assert.DoesNotContain("RawCredentialNumber", propertyNames);
    }

    [Fact]
    public void CandidateCredential_Relationships_UseExplicitDeleteBehaviour()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateCredential));
        Assert.NotNull(entityType);

        var profileFk = entityType.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(CandidateProfile));
        Assert.Equal(DeleteBehavior.Cascade, profileFk.DeleteBehavior);

        var credentialTypeFk = entityType.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(CredentialType));
        Assert.Equal(DeleteBehavior.Restrict, credentialTypeFk.DeleteBehavior);
    }

    [Fact]
    public void CandidateCredential_HasEligibilityAndProtectedNumberIndexes()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateCredential));
        Assert.NotNull(entityType);

        var eligibility = entityType.GetIndexes()
            .SingleOrDefault(i => i.GetDatabaseName() == "IX_CandidateCredentials_Eligibility");
        Assert.NotNull(eligibility);
        Assert.False(eligibility.IsUnique);
        Assert.Equal(
            new[]
            {
                nameof(CandidateCredential.CredentialTypeId),
                nameof(CandidateCredential.VerificationStatus),
                nameof(CandidateCredential.ExpiryDate)
            },
            eligibility.Properties.Select(p => p.Name).ToArray());

        var numberHash = entityType.GetIndexes()
            .SingleOrDefault(i => i.GetDatabaseName() == "UX_CandidateCredentials_Type_NumberHash");
        Assert.NotNull(numberHash);
        Assert.True(numberHash.IsUnique);
        Assert.NotNull(numberHash.GetFilter());
    }

    [Fact]
    public void CandidateCredential_DbSet_IsRegisteredInAppDbContext()
    {
        var dbSetProperty = typeof(AppDbContext).GetProperty(nameof(AppDbContext.CandidateCredentials));
        Assert.NotNull(dbSetProperty);
        Assert.Equal(typeof(DbSet<CandidateCredential>), dbSetProperty.PropertyType);
    }

    [Fact]
    public void CandidateAsset_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateAsset));
        Assert.NotNull(entityType);

        Assert.Equal("CandidateAssets", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(CandidateAsset.Id), primaryKey.Properties.Single().Name);

        var candidateProfileId = entityType.FindProperty(nameof(CandidateAsset.CandidateProfileId));
        Assert.NotNull(candidateProfileId);
        Assert.False(candidateProfileId.IsNullable);

        var assetTypeId = entityType.FindProperty(nameof(CandidateAsset.AssetTypeId));
        Assert.NotNull(assetTypeId);
        Assert.False(assetTypeId.IsNullable);

        var ownershipStatus = entityType.FindProperty(nameof(CandidateAsset.OwnershipStatus));
        Assert.NotNull(ownershipStatus);
        Assert.False(ownershipStatus.IsNullable);
        Assert.Equal(20, ownershipStatus.GetMaxLength());

        var verificationStatus = entityType.FindProperty(nameof(CandidateAsset.VerificationStatus));
        Assert.NotNull(verificationStatus);
        Assert.False(verificationStatus.IsNullable);
        Assert.Equal(30, verificationStatus.GetMaxLength());

        var createdAt = entityType.FindProperty(nameof(CandidateAsset.CreatedAt));
        Assert.NotNull(createdAt);
        Assert.False(createdAt.IsNullable);
    }

    [Fact]
    public void CandidateAsset_HasUniqueIndexPerProfileAndAssetType()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateAsset));
        Assert.NotNull(entityType);

        var uniqueIndex = entityType.GetIndexes()
            .SingleOrDefault(i => i.GetDatabaseName() == "UX_CandidateAssets_Profile_AssetType");

        Assert.NotNull(uniqueIndex);
        Assert.True(uniqueIndex.IsUnique);
        Assert.Equal(
            new[] { nameof(CandidateAsset.CandidateProfileId), nameof(CandidateAsset.AssetTypeId) },
            uniqueIndex.Properties.Select(p => p.Name).ToArray());
    }

    [Fact]
    public void CandidateAsset_Relationships_UseExplicitDeleteBehaviour()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateAsset));
        Assert.NotNull(entityType);

        var profileFk = entityType.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(CandidateProfile));
        Assert.Equal(DeleteBehavior.Cascade, profileFk.DeleteBehavior);

        var assetTypeFk = entityType.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(AssetType));
        Assert.Equal(DeleteBehavior.Restrict, assetTypeFk.DeleteBehavior);
    }

    [Fact]
    public void CandidateAsset_DbSet_IsRegisteredInAppDbContext()
    {
        var dbSetProperty = typeof(AppDbContext).GetProperty(nameof(AppDbContext.CandidateAssets));
        Assert.NotNull(dbSetProperty);
        Assert.Equal(typeof(DbSet<CandidateAsset>), dbSetProperty.PropertyType);
    }
}
