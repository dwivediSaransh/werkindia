using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E06;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E06;

public sealed class CandidateProfileModelConfigurationTests
{
    private readonly AppDbContext _context;

    public CandidateProfileModelConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=Test_Metadata_Only;TrustServerCertificate=True;")
            .Options;

        _context = new AppDbContext(options);
    }

    [Fact]
    public void CandidateProfile_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateProfile));
        Assert.NotNull(entityType);

        Assert.Equal("CandidateProfiles", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(CandidateProfile.Id), primaryKey.Properties.Single().Name);

        var userAccountId = entityType.FindProperty(nameof(CandidateProfile.UserAccountId));
        Assert.NotNull(userAccountId);
        Assert.False(userAccountId.IsNullable);

        var displayName = entityType.FindProperty(nameof(CandidateProfile.DisplayName));
        Assert.NotNull(displayName);
        Assert.True(displayName.IsNullable);
        Assert.Equal(200, displayName.GetMaxLength());

        var profileStatus = entityType.FindProperty(nameof(CandidateProfile.ProfileStatus));
        Assert.NotNull(profileStatus);
        Assert.False(profileStatus.IsNullable);
        Assert.Equal(30, profileStatus.GetMaxLength());

        var visibilityStatus = entityType.FindProperty(nameof(CandidateProfile.VisibilityStatus));
        Assert.NotNull(visibilityStatus);
        Assert.False(visibilityStatus.IsNullable);
        Assert.Equal(30, visibilityStatus.GetMaxLength());

        var createdAt = entityType.FindProperty(nameof(CandidateProfile.CreatedAt));
        Assert.NotNull(createdAt);
        Assert.False(createdAt.IsNullable);
    }

    [Fact]
    public void CandidateProfile_HasUniqueIndexOnUserAccountId()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateProfile));
        Assert.NotNull(entityType);

        var uniqueIndex = entityType.GetIndexes()
            .FirstOrDefault(i => i.IsUnique && i.Properties.Count == 1);
        Assert.NotNull(uniqueIndex);
        Assert.Equal(nameof(CandidateProfile.UserAccountId), uniqueIndex.Properties.Single().Name);
    }

    [Fact]
    public void CandidateProfile_DbSet_IsRegisteredInAppDbContext()
    {
        var dbSetProperty = typeof(AppDbContext).GetProperty(nameof(AppDbContext.CandidateProfiles));
        Assert.NotNull(dbSetProperty);
        Assert.Equal(typeof(DbSet<CandidateProfile>), dbSetProperty.PropertyType);
    }

    [Fact]
    public void CandidateProfile_UserAccountRelationship_IsExplicitlyConfiguredAsRestrictedForeignKey()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateProfile));
        Assert.NotNull(entityType);

        // IW8-121: CandidateProfile.UserAccountId must be a real foreign key, not an unenforced
        // column. Exactly one FK exists on this entity and it targets the owning user account.
        var userAccountFk = entityType.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(UserAccount));

        Assert.Equal(nameof(CandidateProfile.UserAccountId), userAccountFk.Properties.Single().Name);
        Assert.Equal(nameof(UserAccount.Id), userAccountFk.PrincipalKey.Properties.Single().Name);
        Assert.True(userAccountFk.IsRequired);

        // Restrict keeps candidate history: the account row cannot be deleted while a profile
        // references it, so occupations/education/skills/credentials/consent are never cascaded away.
        Assert.Equal(DeleteBehavior.Restrict, userAccountFk.DeleteBehavior);
    }

    [Fact]
    public void CandidateProfile_KeepsDiscoverabilityPrivacyIndexWithoutParallelTable()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateProfile));
        Assert.NotNull(entityType);

        var privacyIndex = entityType.GetIndexes()
            .SingleOrDefault(i => i.GetDatabaseName() == "IX_CandidateProfiles_DiscoverabilityStatus");
        Assert.NotNull(privacyIndex);
        Assert.False(privacyIndex.IsUnique);
        Assert.Equal(nameof(CandidateProfile.DiscoverabilityStatus), privacyIndex.Properties.Single().Name);

        // Discoverability is owned by CandidateProfiles; no parallel entity/table may exist.
        Assert.DoesNotContain(
            _context.Model.GetEntityTypes(),
            e => e.GetTableName() is not null
                 && e.GetTableName()!.Contains("Discoverab", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void CandidateProfile_AddsNoParallelCandidateTable()
    {
        var tableNames = _context.Model.GetEntityTypes()
            .Select(e => e.GetTableName())
            .Where(name => name is not null)
            .ToArray();

        // The candidate profile slice reuses the approved E06 tables; this story introduces no
        // new table, only the missing relationship on CandidateProfiles.
        Assert.Contains("CandidateProfiles", tableNames);
        Assert.DoesNotContain(tableNames, name => name!.Contains("CandidateUser", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(tableNames.Length, tableNames.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }
}
