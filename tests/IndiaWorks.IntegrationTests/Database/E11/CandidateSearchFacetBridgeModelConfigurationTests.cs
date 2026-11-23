using System.Linq;
using IndiaWorks.Domain.E11;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E11;

public sealed class CandidateSearchFacetBridgeModelConfigurationTests
{
    private readonly AppDbContext _context;

    public CandidateSearchFacetBridgeModelConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=Test_Metadata_Only;TrustServerCertificate=True;")
            .Options;

        _context = new AppDbContext(options);
    }

    [Fact]
    public void CandidateSearchSkillBridge_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateSearchSkillBridge));
        Assert.NotNull(entityType);

        Assert.Equal("CandidateSearchSkillBridges", entityType.GetTableName());
        Assert.Equal("dbo", entityType.GetSchema());
        Assert.Equal(nameof(CandidateSearchSkillBridge.Id), entityType.FindPrimaryKey()?.Properties.Single().Name);

        var skillNameProp = entityType.FindProperty(nameof(CandidateSearchSkillBridge.SkillName));
        Assert.NotNull(skillNameProp);
        Assert.False(skillNameProp.IsNullable);
        Assert.Equal(150, skillNameProp.GetMaxLength());

        var fk = entityType.GetForeignKeys().Single();
        Assert.Equal(nameof(CandidateSearchSkillBridge.CandidateSearchProjectionId), fk.Properties.Single().Name);
        Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior);

        var indexes = entityType.GetIndexes().ToList();
        Assert.Contains(indexes, i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(CandidateSearchSkillBridge.SkillId) }));
        Assert.Contains(indexes, i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(CandidateSearchSkillBridge.SkillId), nameof(CandidateSearchSkillBridge.CandidateSearchProjectionId) }));
    }

    [Fact]
    public void CandidateSearchLanguageBridge_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateSearchLanguageBridge));
        Assert.NotNull(entityType);

        Assert.Equal("CandidateSearchLanguageBridges", entityType.GetTableName());
        Assert.Equal("dbo", entityType.GetSchema());

        var langCodeProp = entityType.FindProperty(nameof(CandidateSearchLanguageBridge.LanguageCode));
        Assert.NotNull(langCodeProp);
        Assert.False(langCodeProp.IsNullable);
        Assert.Equal(10, langCodeProp.GetMaxLength());

        var fk = entityType.GetForeignKeys().Single();
        Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior);

        var indexes = entityType.GetIndexes().ToList();
        Assert.Contains(indexes, i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(CandidateSearchLanguageBridge.LanguageCode) }));
    }

    [Fact]
    public void CandidateSearchCredentialBridge_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateSearchCredentialBridge));
        Assert.NotNull(entityType);

        Assert.Equal("CandidateSearchCredentialBridges", entityType.GetTableName());
        Assert.Equal("dbo", entityType.GetSchema());

        var credNameProp = entityType.FindProperty(nameof(CandidateSearchCredentialBridge.CredentialTypeName));
        Assert.NotNull(credNameProp);
        Assert.False(credNameProp.IsNullable);
        Assert.Equal(150, credNameProp.GetMaxLength());

        var isVerifiedProp = entityType.FindProperty(nameof(CandidateSearchCredentialBridge.IsVerified));
        Assert.NotNull(isVerifiedProp);
        Assert.False(isVerifiedProp.IsNullable);

        var fk = entityType.GetForeignKeys().Single();
        Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior);

        var indexes = entityType.GetIndexes().ToList();
        Assert.Contains(indexes, i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(CandidateSearchCredentialBridge.CredentialTypeId) }));
    }

    [Fact]
    public void CandidateSearchGeographyBridge_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateSearchGeographyBridge));
        Assert.NotNull(entityType);

        Assert.Equal("CandidateSearchGeographyBridges", entityType.GetTableName());
        Assert.Equal("dbo", entityType.GetSchema());

        var cityProp = entityType.FindProperty(nameof(CandidateSearchGeographyBridge.City));
        Assert.NotNull(cityProp);
        Assert.False(cityProp.IsNullable);
        Assert.Equal(100, cityProp.GetMaxLength());

        var stateProp = entityType.FindProperty(nameof(CandidateSearchGeographyBridge.State));
        Assert.NotNull(stateProp);
        Assert.False(stateProp.IsNullable);
        Assert.Equal(100, stateProp.GetMaxLength());

        Assert.Equal(9, entityType.FindProperty(nameof(CandidateSearchGeographyBridge.Latitude))?.GetPrecision());
        Assert.Equal(6, entityType.FindProperty(nameof(CandidateSearchGeographyBridge.Latitude))?.GetScale());

        var fk = entityType.GetForeignKeys().Single();
        Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior);

        var indexes = entityType.GetIndexes().ToList();
        Assert.Contains(indexes, i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(CandidateSearchGeographyBridge.GeographyId) }));
        Assert.Contains(indexes, i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(CandidateSearchGeographyBridge.City), nameof(CandidateSearchGeographyBridge.State) }));
    }

    [Fact]
    public void CandidateSearchRoleBridge_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateSearchRoleBridge));
        Assert.NotNull(entityType);

        Assert.Equal("CandidateSearchRoleBridges", entityType.GetTableName());
        Assert.Equal("dbo", entityType.GetSchema());

        var roleNameProp = entityType.FindProperty(nameof(CandidateSearchRoleBridge.RoleName));
        Assert.NotNull(roleNameProp);
        Assert.False(roleNameProp.IsNullable);
        Assert.Equal(150, roleNameProp.GetMaxLength());

        var isPrimaryProp = entityType.FindProperty(nameof(CandidateSearchRoleBridge.IsPrimary));
        Assert.NotNull(isPrimaryProp);
        Assert.False(isPrimaryProp.IsNullable);

        var fk = entityType.GetForeignKeys().Single();
        Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior);

        var indexes = entityType.GetIndexes().ToList();
        Assert.Contains(indexes, i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(CandidateSearchRoleBridge.RoleId) }));
    }

    [Fact]
    public void CandidateSearchWorkPreferenceBridge_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateSearchWorkPreferenceBridge));
        Assert.NotNull(entityType);

        Assert.Equal("CandidateSearchWorkPreferenceBridges", entityType.GetTableName());
        Assert.Equal("dbo", entityType.GetSchema());

        var workModeProp = entityType.FindProperty(nameof(CandidateSearchWorkPreferenceBridge.WorkMode));
        Assert.NotNull(workModeProp);
        Assert.False(workModeProp.IsNullable);

        var engModeProp = entityType.FindProperty(nameof(CandidateSearchWorkPreferenceBridge.EngagementMode));
        Assert.NotNull(engModeProp);
        Assert.False(engModeProp.IsNullable);

        var fk = entityType.GetForeignKeys().Single();
        Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior);

        var indexes = entityType.GetIndexes().ToList();
        Assert.Contains(indexes, i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(CandidateSearchWorkPreferenceBridge.WorkMode) }));
        Assert.Contains(indexes, i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(CandidateSearchWorkPreferenceBridge.EngagementMode) }));
    }
}
