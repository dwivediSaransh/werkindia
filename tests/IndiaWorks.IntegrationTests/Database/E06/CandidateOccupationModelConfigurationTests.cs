using IndiaWorks.Domain.E06;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E06;

public sealed class CandidateOccupationModelConfigurationTests
{
    private readonly AppDbContext _context;

    public CandidateOccupationModelConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=Test_Metadata_Only;TrustServerCertificate=True;")
            .Options;

        _context = new AppDbContext(options);
    }

    [Fact]
    public void CandidateOccupation_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateOccupation));
        Assert.NotNull(entityType);

        Assert.Equal("CandidateOccupations", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(CandidateOccupation.Id), primaryKey.Properties.Single().Name);

        var candidateProfileId = entityType.FindProperty(nameof(CandidateOccupation.CandidateProfileId));
        Assert.NotNull(candidateProfileId);
        Assert.False(candidateProfileId.IsNullable);

        var roleId = entityType.FindProperty(nameof(CandidateOccupation.RoleId));
        Assert.NotNull(roleId);
        Assert.False(roleId.IsNullable);

        var specialisationId = entityType.FindProperty(nameof(CandidateOccupation.SpecialisationId));
        Assert.NotNull(specialisationId);
        Assert.True(specialisationId.IsNullable);

        var isPrimary = entityType.FindProperty(nameof(CandidateOccupation.IsPrimary));
        Assert.NotNull(isPrimary);
        Assert.False(isPrimary.IsNullable);

        var isCurrent = entityType.FindProperty(nameof(CandidateOccupation.IsCurrent));
        Assert.NotNull(isCurrent);
        Assert.False(isCurrent.IsNullable);

        var experienceMonths = entityType.FindProperty(nameof(CandidateOccupation.ExperienceMonths));
        Assert.NotNull(experienceMonths);
        Assert.False(experienceMonths.IsNullable);

        var verificationStatus = entityType.FindProperty(nameof(CandidateOccupation.VerificationStatus));
        Assert.NotNull(verificationStatus);
        Assert.False(verificationStatus.IsNullable);
        Assert.Equal(30, verificationStatus.GetMaxLength());

        var createdAt = entityType.FindProperty(nameof(CandidateOccupation.CreatedAt));
        Assert.NotNull(createdAt);
        Assert.False(createdAt.IsNullable);

        var updatedAt = entityType.FindProperty(nameof(CandidateOccupation.UpdatedAt));
        Assert.NotNull(updatedAt);
        Assert.True(updatedAt.IsNullable);
    }

    [Fact]
    public void CandidateOccupation_HasFilteredUniqueIndexForSinglePrimaryOccupation()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateOccupation));
        Assert.NotNull(entityType);

        var primaryIndex = entityType.GetIndexes()
            .SingleOrDefault(i => i.GetDatabaseName() == "UX_CandidateOccupations_Profile_Primary");

        Assert.NotNull(primaryIndex);
        Assert.True(primaryIndex.IsUnique);
        Assert.Equal(nameof(CandidateOccupation.CandidateProfileId), primaryIndex.Properties.Single().Name);
        Assert.Equal("[IsPrimary] = 1", primaryIndex.GetFilter());
    }

    [Fact]
    public void CandidateOccupation_HasFilteredUniqueIndexesForRoleAndSpecialisation()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateOccupation));
        Assert.NotNull(entityType);

        var withoutSpec = entityType.GetIndexes()
            .SingleOrDefault(i => i.GetDatabaseName() == "UX_CandidateOccupations_Profile_Role_NoSpec");
        Assert.NotNull(withoutSpec);
        Assert.True(withoutSpec.IsUnique);
        Assert.Equal("[SpecialisationId] IS NULL", withoutSpec.GetFilter());
        Assert.Equal(
            new[] { nameof(CandidateOccupation.CandidateProfileId), nameof(CandidateOccupation.RoleId) },
            withoutSpec.Properties.Select(p => p.Name).ToArray());

        var withSpec = entityType.GetIndexes()
            .SingleOrDefault(i => i.GetDatabaseName() == "UX_CandidateOccupations_Profile_Role_Spec");
        Assert.NotNull(withSpec);
        Assert.True(withSpec.IsUnique);
        Assert.Equal("[SpecialisationId] IS NOT NULL", withSpec.GetFilter());
        Assert.Equal(
            new[]
            {
                nameof(CandidateOccupation.CandidateProfileId),
                nameof(CandidateOccupation.RoleId),
                nameof(CandidateOccupation.SpecialisationId)
            },
            withSpec.Properties.Select(p => p.Name).ToArray());
    }

    [Fact]
    public void CandidateOccupation_Relationships_UseExplicitDeleteBehaviour()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateOccupation));
        Assert.NotNull(entityType);

        var profileFk = entityType.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(CandidateProfile));
        Assert.Equal(DeleteBehavior.Cascade, profileFk.DeleteBehavior);

        var roleFk = entityType.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(IndiaWorks.Domain.E03.Role));
        Assert.Equal(DeleteBehavior.Restrict, roleFk.DeleteBehavior);

        var specFk = entityType.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(IndiaWorks.Domain.E03.Specialisation));
        Assert.Equal(DeleteBehavior.Restrict, specFk.DeleteBehavior);
    }

    [Fact]
    public void CandidateOccupation_DbSet_IsRegisteredInAppDbContext()
    {
        var dbSetProperty = typeof(AppDbContext).GetProperty(nameof(AppDbContext.CandidateOccupations));
        Assert.NotNull(dbSetProperty);
        Assert.Equal(typeof(DbSet<CandidateOccupation>), dbSetProperty.PropertyType);
    }
}
