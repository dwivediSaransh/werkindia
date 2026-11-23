using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E06;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E06;

public sealed class CandidateEducationModelConfigurationTests
{
    private readonly AppDbContext _context;

    public CandidateEducationModelConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=Test_Metadata_Only;TrustServerCertificate=True;")
            .Options;

        _context = new AppDbContext(options);
    }

    [Fact]
    public void CandidateEducation_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateEducation));
        Assert.NotNull(entityType);

        Assert.Equal("CandidateEducations", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(CandidateEducation.Id), primaryKey.Properties.Single().Name);

        var candidateProfileId = entityType.FindProperty(nameof(CandidateEducation.CandidateProfileId));
        Assert.NotNull(candidateProfileId);
        Assert.False(candidateProfileId.IsNullable);

        var educationLevelCode = entityType.FindProperty(nameof(CandidateEducation.EducationLevelCode));
        Assert.NotNull(educationLevelCode);
        Assert.False(educationLevelCode.IsNullable);
        Assert.Equal(30, educationLevelCode.GetMaxLength());

        var courseCode = entityType.FindProperty(nameof(CandidateEducation.CourseCode));
        Assert.NotNull(courseCode);
        Assert.True(courseCode.IsNullable);
        Assert.Equal(60, courseCode.GetMaxLength());

        var fieldOfStudy = entityType.FindProperty(nameof(CandidateEducation.FieldOfStudy));
        Assert.NotNull(fieldOfStudy);
        Assert.True(fieldOfStudy.IsNullable);
        Assert.Equal(150, fieldOfStudy.GetMaxLength());

        var institution = entityType.FindProperty(nameof(CandidateEducation.Institution));
        Assert.NotNull(institution);
        Assert.True(institution.IsNullable);
        Assert.Equal(250, institution.GetMaxLength());

        var completionYear = entityType.FindProperty(nameof(CandidateEducation.CompletionYear));
        Assert.NotNull(completionYear);
        Assert.True(completionYear.IsNullable);

        var isHighest = entityType.FindProperty(nameof(CandidateEducation.IsHighest));
        Assert.NotNull(isHighest);
        Assert.False(isHighest.IsNullable);

        var verificationStatus = entityType.FindProperty(nameof(CandidateEducation.VerificationStatus));
        Assert.NotNull(verificationStatus);
        Assert.False(verificationStatus.IsNullable);
        Assert.Equal(30, verificationStatus.GetMaxLength());

        var createdAt = entityType.FindProperty(nameof(CandidateEducation.CreatedAt));
        Assert.NotNull(createdAt);
        Assert.False(createdAt.IsNullable);

        var updatedAt = entityType.FindProperty(nameof(CandidateEducation.UpdatedAt));
        Assert.NotNull(updatedAt);
        Assert.True(updatedAt.IsNullable);
    }

    [Fact]
    public void CandidateEducation_HasFilteredUniqueIndexForSingleHighestRecord()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateEducation));
        Assert.NotNull(entityType);

        var highestIndex = entityType.GetIndexes()
            .SingleOrDefault(i => i.GetDatabaseName() == "UX_CandidateEducations_Profile_Highest");

        Assert.NotNull(highestIndex);
        Assert.True(highestIndex.IsUnique);
        Assert.Equal(nameof(CandidateEducation.CandidateProfileId), highestIndex.Properties.Single().Name);
        Assert.Equal("[IsHighest] = 1", highestIndex.GetFilter());
    }

    [Fact]
    public void CandidateEducation_Relationships_UseExplicitDeleteBehaviour()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateEducation));
        Assert.NotNull(entityType);

        var profileFk = entityType.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(CandidateProfile));
        Assert.Equal(DeleteBehavior.Cascade, profileFk.DeleteBehavior);
    }

    [Fact]
    public void CandidateEducation_DbSet_IsRegisteredInAppDbContext()
    {
        var dbSetProperty = typeof(AppDbContext).GetProperty(nameof(AppDbContext.CandidateEducations));
        Assert.NotNull(dbSetProperty);
        Assert.Equal(typeof(DbSet<CandidateEducation>), dbSetProperty.PropertyType);
    }
}
