using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E06;

public sealed class CandidateWorkLocationPreferenceModelConfigurationTests
{
    private readonly AppDbContext _context;

    public CandidateWorkLocationPreferenceModelConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=Test_Metadata_Only;TrustServerCertificate=True;")
            .Options;

        _context = new AppDbContext(options);
    }

    [Fact]
    public void CandidateWorkPreference_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateWorkPreference));
        Assert.NotNull(entityType);

        Assert.Equal("CandidateWorkPreferences", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(CandidateWorkPreference.Id), primaryKey.Properties.Single().Name);

        var candidateProfileId = entityType.FindProperty(nameof(CandidateWorkPreference.CandidateProfileId));
        Assert.NotNull(candidateProfileId);
        Assert.False(candidateProfileId.IsNullable);

        var expectedMonthlyMin = entityType.FindProperty(nameof(CandidateWorkPreference.ExpectedMonthlyMin));
        Assert.NotNull(expectedMonthlyMin);
        Assert.True(expectedMonthlyMin.IsNullable);
        Assert.Equal(18, expectedMonthlyMin.GetPrecision());
        Assert.Equal(2, expectedMonthlyMin.GetScale());

        var expectedMonthlyMax = entityType.FindProperty(nameof(CandidateWorkPreference.ExpectedMonthlyMax));
        Assert.NotNull(expectedMonthlyMax);
        Assert.True(expectedMonthlyMax.IsNullable);

        var noticePeriodDays = entityType.FindProperty(nameof(CandidateWorkPreference.NoticePeriodDays));
        Assert.NotNull(noticePeriodDays);
        Assert.True(noticePeriodDays.IsNullable);

        var availableFrom = entityType.FindProperty(nameof(CandidateWorkPreference.AvailableFrom));
        Assert.NotNull(availableFrom);
        Assert.True(availableFrom.IsNullable);

        var willingToRelocate = entityType.FindProperty(nameof(CandidateWorkPreference.WillingToRelocate));
        Assert.NotNull(willingToRelocate);
        Assert.True(willingToRelocate.IsNullable);

        var createdAt = entityType.FindProperty(nameof(CandidateWorkPreference.CreatedAt));
        Assert.NotNull(createdAt);
        Assert.False(createdAt.IsNullable);

        var updatedAt = entityType.FindProperty(nameof(CandidateWorkPreference.UpdatedAt));
        Assert.NotNull(updatedAt);
        Assert.True(updatedAt.IsNullable);
    }

    [Fact]
    public void CandidateWorkPreference_PersistsMultiSelectPreferencesAsJsonColumns()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateWorkPreference));
        Assert.NotNull(entityType);

        var engagementModes = entityType.FindProperty(nameof(CandidateWorkPreference.PreferredEngagementModes));
        Assert.NotNull(engagementModes);
        Assert.Equal("PreferredEngagementModesJson", engagementModes.GetColumnName());
        Assert.Equal("nvarchar(max)", engagementModes.GetColumnType());
        Assert.NotNull(engagementModes.GetValueConverter());

        var workModes = entityType.FindProperty(nameof(CandidateWorkPreference.PreferredWorkModes));
        Assert.NotNull(workModes);
        Assert.Equal("PreferredWorkModesJson", workModes.GetColumnName());
        Assert.NotNull(workModes.GetValueConverter());

        var shiftTypes = entityType.FindProperty(nameof(CandidateWorkPreference.PreferredShiftTypeCodes));
        Assert.NotNull(shiftTypes);
        Assert.Equal("PreferredShiftTypesJson", shiftTypes.GetColumnName());
        Assert.NotNull(shiftTypes.GetValueConverter());
    }

    [Fact]
    public void CandidateWorkPreference_HasUniqueIndexOnCandidateProfileId()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateWorkPreference));
        Assert.NotNull(entityType);

        var uniqueIndex = entityType.GetIndexes()
            .SingleOrDefault(i => i.GetDatabaseName() == "UX_CandidateWorkPreferences_CandidateProfileId");

        Assert.NotNull(uniqueIndex);
        Assert.True(uniqueIndex.IsUnique);
        Assert.Equal(nameof(CandidateWorkPreference.CandidateProfileId), uniqueIndex.Properties.Single().Name);
    }

    [Fact]
    public void CandidateWorkPreference_HasProductCheckConstraints()
    {
        var entityType = _context.GetService<IDesignTimeModel>()
            .Model
            .FindEntityType(typeof(CandidateWorkPreference));
        Assert.NotNull(entityType);

        var constraints = entityType.GetCheckConstraints().Select(c => c.Name).ToArray();

        Assert.Contains("CK_CandidateWorkPreferences_ExpectedMonthlyMin", constraints);
        Assert.Contains("CK_CandidateWorkPreferences_ExpectedMonthlyMax", constraints);
        Assert.Contains("CK_CandidateWorkPreferences_ExpectedMonthlyRange", constraints);
        Assert.Contains("CK_CandidateWorkPreferences_NoticePeriodDays", constraints);
    }

    [Fact]
    public void CandidateLocationPreference_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateLocationPreference));
        Assert.NotNull(entityType);

        Assert.Equal("CandidateLocationPreferences", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(CandidateLocationPreference.Id), primaryKey.Properties.Single().Name);

        var candidateProfileId = entityType.FindProperty(nameof(CandidateLocationPreference.CandidateProfileId));
        Assert.NotNull(candidateProfileId);
        Assert.False(candidateProfileId.IsNullable);

        var geographyId = entityType.FindProperty(nameof(CandidateLocationPreference.GeographyId));
        Assert.NotNull(geographyId);
        Assert.False(geographyId.IsNullable);

        var radiusKm = entityType.FindProperty(nameof(CandidateLocationPreference.RadiusKm));
        Assert.NotNull(radiusKm);
        Assert.True(radiusKm.IsNullable);
        Assert.Equal(8, radiusKm.GetPrecision());
        Assert.Equal(2, radiusKm.GetScale());

        var priority = entityType.FindProperty(nameof(CandidateLocationPreference.Priority));
        Assert.NotNull(priority);
        Assert.False(priority.IsNullable);

        var isCurrentLocation = entityType.FindProperty(nameof(CandidateLocationPreference.IsCurrentLocation));
        Assert.NotNull(isCurrentLocation);
        Assert.False(isCurrentLocation.IsNullable);

        var willingToRelocateHere = entityType.FindProperty(nameof(CandidateLocationPreference.WillingToRelocateHere));
        Assert.NotNull(willingToRelocateHere);
        Assert.True(willingToRelocateHere.IsNullable);
    }

    [Fact]
    public void CandidateLocationPreference_HasUniqueGeographyAndSingleCurrentLocationIndexes()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateLocationPreference));
        Assert.NotNull(entityType);

        var geographyIndex = entityType.GetIndexes()
            .SingleOrDefault(i => i.GetDatabaseName() == "UX_CandidateLocationPreferences_Profile_Geography");
        Assert.NotNull(geographyIndex);
        Assert.True(geographyIndex.IsUnique);
        Assert.Equal(
            new[] { nameof(CandidateLocationPreference.CandidateProfileId), nameof(CandidateLocationPreference.GeographyId) },
            geographyIndex.Properties.Select(p => p.Name).ToArray());

        var currentIndex = entityType.GetIndexes()
            .SingleOrDefault(i => i.GetDatabaseName() == "UX_CandidateLocationPreferences_Profile_Current");
        Assert.NotNull(currentIndex);
        Assert.True(currentIndex.IsUnique);
        Assert.Equal(nameof(CandidateLocationPreference.CandidateProfileId), currentIndex.Properties.Single().Name);
        Assert.Equal("[IsCurrentLocation] = 1", currentIndex.GetFilter());
    }

    [Fact]
    public void CandidateLocationPreference_Relationships_UseExplicitDeleteBehaviour()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateLocationPreference));
        Assert.NotNull(entityType);

        var profileFk = entityType.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(CandidateProfile));
        Assert.Equal(DeleteBehavior.Cascade, profileFk.DeleteBehavior);

        var geographyFk = entityType.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(IndiaWorks.Domain.E03.Geography));
        Assert.Equal(DeleteBehavior.Restrict, geographyFk.DeleteBehavior);
    }

    [Fact]
    public void PreferenceEntities_ReuseCanonicalConceptsAndAreRegisteredInAppDbContext()
    {
        // Engagement modes reuse the canonical E05 EngagementMode contract rather than a parallel enum.
        var engagementModes = typeof(CandidateWorkPreference).GetProperty(nameof(CandidateWorkPreference.PreferredEngagementModes));
        Assert.NotNull(engagementModes);
        Assert.Equal(typeof(IReadOnlyList<EngagementMode>), engagementModes.PropertyType);

        var workModes = typeof(CandidateWorkPreference).GetProperty(nameof(CandidateWorkPreference.PreferredWorkModes));
        Assert.NotNull(workModes);
        Assert.Equal(typeof(IReadOnlyList<WorkMode>), workModes.PropertyType);

        // Preferred locations reference the canonical E03 Geography hierarchy.
        var geography = typeof(CandidateLocationPreference).GetProperty(nameof(CandidateLocationPreference.Geography));
        Assert.NotNull(geography);
        Assert.Equal(typeof(IndiaWorks.Domain.E03.Geography), geography.PropertyType);

        var workPreferenceSet = typeof(AppDbContext).GetProperty(nameof(AppDbContext.CandidateWorkPreferences));
        Assert.NotNull(workPreferenceSet);
        Assert.Equal(typeof(DbSet<CandidateWorkPreference>), workPreferenceSet.PropertyType);

        var locationPreferenceSet = typeof(AppDbContext).GetProperty(nameof(AppDbContext.CandidateLocationPreferences));
        Assert.NotNull(locationPreferenceSet);
        Assert.Equal(typeof(DbSet<CandidateLocationPreference>), locationPreferenceSet.PropertyType);
    }
}
