using System.Linq;
using IndiaWorks.Domain.E11;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E11;

public sealed class CandidateSearchProjectionModelConfigurationTests
{
    private readonly AppDbContext _context;

    public CandidateSearchProjectionModelConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=Test_Metadata_Only;TrustServerCertificate=True;")
            .Options;

        _context = new AppDbContext(options);
    }

    [Fact]
    public void CandidateSearchProjection_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateSearchProjection));
        Assert.NotNull(entityType);

        Assert.Equal("CandidateSearchProjections", entityType.GetTableName());
        Assert.Equal("dbo", entityType.GetSchema());
        Assert.Equal(nameof(CandidateSearchProjection.Id), entityType.FindPrimaryKey()?.Properties.Single().Name);

        AssertRequired(nameof(CandidateSearchProjection.CandidateProfileId));
        AssertRequired(nameof(CandidateSearchProjection.UserAccountId));
        AssertRequired(nameof(CandidateSearchProjection.ProfileStatus));
        AssertRequired(nameof(CandidateSearchProjection.VisibilityStatus));
        AssertRequired(nameof(CandidateSearchProjection.DiscoverabilityStatus));
        AssertRequired(nameof(CandidateSearchProjection.IsSearchable));
        AssertRequired(nameof(CandidateSearchProjection.ExperienceMonths));
        AssertRequired(nameof(CandidateSearchProjection.Currency));
        AssertRequired(nameof(CandidateSearchProjection.WillingToRelocate));
        AssertRequired(nameof(CandidateSearchProjection.IsIdentityVerified));
        AssertRequired(nameof(CandidateSearchProjection.IsMobileVerified));
        AssertRequired(nameof(CandidateSearchProjection.IsEmailVerified));
        AssertRequired(nameof(CandidateSearchProjection.IsCriminalCheckCleared));
        AssertRequired(nameof(CandidateSearchProjection.ProfileCompletenessPct));
        AssertRequired(nameof(CandidateSearchProjection.CreatedAt));

        AssertNullable(nameof(CandidateSearchProjection.DisplayName));
        AssertNullable(nameof(CandidateSearchProjection.RoleId));
        AssertNullable(nameof(CandidateSearchProjection.RoleName));
        AssertNullable(nameof(CandidateSearchProjection.JobFamilyId));
        AssertNullable(nameof(CandidateSearchProjection.JobFamilyName));
        AssertNullable(nameof(CandidateSearchProjection.SpecialisationId));
        AssertNullable(nameof(CandidateSearchProjection.SpecialisationName));
        AssertNullable(nameof(CandidateSearchProjection.CurrentSalary));
        AssertNullable(nameof(CandidateSearchProjection.ExpectedSalary));
        AssertNullable(nameof(CandidateSearchProjection.NoticePeriodDays));
        AssertNullable(nameof(CandidateSearchProjection.PrimaryGeographyId));
        AssertNullable(nameof(CandidateSearchProjection.City));
        AssertNullable(nameof(CandidateSearchProjection.State));
        AssertNullable(nameof(CandidateSearchProjection.District));
        AssertNullable(nameof(CandidateSearchProjection.Pincode));
        AssertNullable(nameof(CandidateSearchProjection.Latitude));
        AssertNullable(nameof(CandidateSearchProjection.Longitude));
        AssertNullable(nameof(CandidateSearchProjection.PreferredWorkMode));
        AssertNullable(nameof(CandidateSearchProjection.PreferredEngagementMode));
        AssertNullable(nameof(CandidateSearchProjection.HighestEducationLevel));
        AssertNullable(nameof(CandidateSearchProjection.EducationFieldOfStudy));
        AssertNullable(nameof(CandidateSearchProjection.VerificationFlagsCsv));
        AssertNullable(nameof(CandidateSearchProjection.UpdatedAt));
        AssertNullable(nameof(CandidateSearchProjection.LastActiveAt));

        // Precision checks
        Assert.Equal(18, entityType.FindProperty(nameof(CandidateSearchProjection.CurrentSalary))?.GetPrecision());
        Assert.Equal(2, entityType.FindProperty(nameof(CandidateSearchProjection.CurrentSalary))?.GetScale());
        Assert.Equal(18, entityType.FindProperty(nameof(CandidateSearchProjection.ExpectedSalary))?.GetPrecision());
        Assert.Equal(2, entityType.FindProperty(nameof(CandidateSearchProjection.ExpectedSalary))?.GetScale());
        Assert.Equal(9, entityType.FindProperty(nameof(CandidateSearchProjection.Latitude))?.GetPrecision());
        Assert.Equal(6, entityType.FindProperty(nameof(CandidateSearchProjection.Latitude))?.GetScale());
        Assert.Equal(9, entityType.FindProperty(nameof(CandidateSearchProjection.Longitude))?.GetPrecision());
        Assert.Equal(6, entityType.FindProperty(nameof(CandidateSearchProjection.Longitude))?.GetScale());

        // Indexes
        var indexes = entityType.GetIndexes().ToList();
        var uniqueProfileIdx = indexes.SingleOrDefault(i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(CandidateSearchProjection.CandidateProfileId) }));
        Assert.NotNull(uniqueProfileIdx);
        Assert.True(uniqueProfileIdx.IsUnique);

        var searchableRoleExpIdx = indexes.SingleOrDefault(i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(CandidateSearchProjection.IsSearchable), nameof(CandidateSearchProjection.RoleId), nameof(CandidateSearchProjection.ExperienceMonths) }));
        Assert.NotNull(searchableRoleExpIdx);

        var searchableLocationIdx = indexes.SingleOrDefault(i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(CandidateSearchProjection.IsSearchable), nameof(CandidateSearchProjection.City), nameof(CandidateSearchProjection.State) }));
        Assert.NotNull(searchableLocationIdx);
    }

    private void AssertRequired(string propertyName)
    {
        var property = _context.Model.FindEntityType(typeof(CandidateSearchProjection))?.FindProperty(propertyName);
        Assert.NotNull(property);
        Assert.False(property.IsNullable);
    }

    private void AssertNullable(string propertyName)
    {
        var property = _context.Model.FindEntityType(typeof(CandidateSearchProjection))?.FindProperty(propertyName);
        Assert.NotNull(property);
        Assert.True(property.IsNullable);
    }
}
