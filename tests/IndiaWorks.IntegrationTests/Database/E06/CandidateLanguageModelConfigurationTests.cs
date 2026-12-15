using IndiaWorks.Domain.E06;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E06;

public sealed class CandidateLanguageModelConfigurationTests
{
    private readonly AppDbContext _context;

    public CandidateLanguageModelConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=Test_Metadata_Only;TrustServerCertificate=True;")
            .Options;

        _context = new AppDbContext(options);
    }

    [Fact]
    public void CandidateLanguage_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateLanguage));
        Assert.NotNull(entityType);

        Assert.Equal("CandidateLanguages", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(CandidateLanguage.Id), primaryKey.Properties.Single().Name);

        var candidateProfileId = entityType.FindProperty(nameof(CandidateLanguage.CandidateProfileId));
        Assert.NotNull(candidateProfileId);
        Assert.False(candidateProfileId.IsNullable);

        var languageCode = entityType.FindProperty(nameof(CandidateLanguage.LanguageCode));
        Assert.NotNull(languageCode);
        Assert.False(languageCode.IsNullable);
        Assert.Equal(10, languageCode.GetMaxLength());

        var speakingLevel = entityType.FindProperty(nameof(CandidateLanguage.SpeakingLevel));
        Assert.NotNull(speakingLevel);
        Assert.True(speakingLevel.IsNullable);
        Assert.Equal(20, speakingLevel.GetMaxLength());

        var readingLevel = entityType.FindProperty(nameof(CandidateLanguage.ReadingLevel));
        Assert.NotNull(readingLevel);
        Assert.True(readingLevel.IsNullable);
        Assert.Equal(20, readingLevel.GetMaxLength());

        var writingLevel = entityType.FindProperty(nameof(CandidateLanguage.WritingLevel));
        Assert.NotNull(writingLevel);
        Assert.True(writingLevel.IsNullable);
        Assert.Equal(20, writingLevel.GetMaxLength());

        var createdAt = entityType.FindProperty(nameof(CandidateLanguage.CreatedAt));
        Assert.NotNull(createdAt);
        Assert.False(createdAt.IsNullable);
    }

    [Fact]
    public void CandidateLanguage_HasUniqueIndexPerProfileAndLanguage()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateLanguage));
        Assert.NotNull(entityType);

        var uniqueIndex = entityType.GetIndexes()
            .SingleOrDefault(i => i.GetDatabaseName() == "UX_CandidateLanguages_Profile_Language");

        Assert.NotNull(uniqueIndex);
        Assert.True(uniqueIndex.IsUnique);
        Assert.Equal(
            new[] { nameof(CandidateLanguage.CandidateProfileId), nameof(CandidateLanguage.LanguageCode) },
            uniqueIndex.Properties.Select(p => p.Name).ToArray());
    }

    [Fact]
    public void CandidateLanguage_Relationships_UseExplicitDeleteBehaviour()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateLanguage));
        Assert.NotNull(entityType);

        var profileFk = entityType.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(CandidateProfile));
        Assert.Equal(DeleteBehavior.Cascade, profileFk.DeleteBehavior);
    }

    [Fact]
    public void CandidateLanguage_DbSet_IsRegisteredInAppDbContext()
    {
        var dbSetProperty = typeof(AppDbContext).GetProperty(nameof(AppDbContext.CandidateLanguages));
        Assert.NotNull(dbSetProperty);
        Assert.Equal(typeof(DbSet<CandidateLanguage>), dbSetProperty.PropertyType);
    }
}
