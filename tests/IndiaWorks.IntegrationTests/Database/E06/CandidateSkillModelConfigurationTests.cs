using IndiaWorks.Domain.E06;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E06;

public sealed class CandidateSkillModelConfigurationTests
{
    private readonly AppDbContext _context;

    public CandidateSkillModelConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=Test_Metadata_Only;TrustServerCertificate=True;")
            .Options;

        _context = new AppDbContext(options);
    }

    [Fact]
    public void CandidateSkill_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateSkill));
        Assert.NotNull(entityType);

        Assert.Equal("CandidateSkills", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(CandidateSkill.Id), primaryKey.Properties.Single().Name);

        var candidateProfileId = entityType.FindProperty(nameof(CandidateSkill.CandidateProfileId));
        Assert.NotNull(candidateProfileId);
        Assert.False(candidateProfileId.IsNullable);

        var skillId = entityType.FindProperty(nameof(CandidateSkill.SkillId));
        Assert.NotNull(skillId);
        Assert.False(skillId.IsNullable);

        var proficiency = entityType.FindProperty(nameof(CandidateSkill.Proficiency));
        Assert.NotNull(proficiency);
        Assert.True(proficiency.IsNullable);
        Assert.Equal(30, proficiency.GetMaxLength());

        var experienceMonths = entityType.FindProperty(nameof(CandidateSkill.ExperienceMonths));
        Assert.NotNull(experienceMonths);
        Assert.False(experienceMonths.IsNullable);

        var lastUsedDate = entityType.FindProperty(nameof(CandidateSkill.LastUsedDate));
        Assert.NotNull(lastUsedDate);
        Assert.True(lastUsedDate.IsNullable);

        var verificationStatus = entityType.FindProperty(nameof(CandidateSkill.VerificationStatus));
        Assert.NotNull(verificationStatus);
        Assert.False(verificationStatus.IsNullable);
        Assert.Equal(30, verificationStatus.GetMaxLength());

        var createdAt = entityType.FindProperty(nameof(CandidateSkill.CreatedAt));
        Assert.NotNull(createdAt);
        Assert.False(createdAt.IsNullable);
    }

    [Fact]
    public void CandidateSkill_HasUniqueIndexPerProfileAndSkill()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateSkill));
        Assert.NotNull(entityType);

        var uniqueIndex = entityType.GetIndexes()
            .SingleOrDefault(i => i.GetDatabaseName() == "UX_CandidateSkills_Profile_Skill");

        Assert.NotNull(uniqueIndex);
        Assert.True(uniqueIndex.IsUnique);
        Assert.Equal(
            new[] { nameof(CandidateSkill.CandidateProfileId), nameof(CandidateSkill.SkillId) },
            uniqueIndex.Properties.Select(p => p.Name).ToArray());
    }

    [Fact]
    public void CandidateSkill_Relationships_UseExplicitDeleteBehaviour()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateSkill));
        Assert.NotNull(entityType);

        var profileFk = entityType.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(CandidateProfile));
        Assert.Equal(DeleteBehavior.Cascade, profileFk.DeleteBehavior);

        var skillFk = entityType.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(IndiaWorks.Domain.E03.Skill));
        Assert.Equal(DeleteBehavior.Restrict, skillFk.DeleteBehavior);
    }

    [Fact]
    public void CandidateSkill_DbSet_IsRegisteredInAppDbContext()
    {
        var dbSetProperty = typeof(AppDbContext).GetProperty(nameof(AppDbContext.CandidateSkills));
        Assert.NotNull(dbSetProperty);
        Assert.Equal(typeof(DbSet<CandidateSkill>), dbSetProperty.PropertyType);
    }
}
