using IndiaWorks.Domain.E06;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E06;

/// <summary>
/// IW8-120: explicit EF model configuration for the candidate consent entity and the approved
/// CandidateProfile.DiscoverabilityStatus column (metadata only, no database required).
/// </summary>
public sealed class CandidateConsentModelConfigurationTests
{
    private readonly AppDbContext _context;

    public CandidateConsentModelConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=Test_Metadata_Only;TrustServerCertificate=True;")
            .Options;

        _context = new AppDbContext(options);
    }

    [Fact]
    public void CandidateConsent_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateConsent));
        Assert.NotNull(entityType);

        Assert.Equal("CandidateConsents", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(CandidateConsent.Id), primaryKey.Properties.Single().Name);

        var candidateProfileId = entityType.FindProperty(nameof(CandidateConsent.CandidateProfileId));
        Assert.NotNull(candidateProfileId);
        Assert.False(candidateProfileId.IsNullable);

        var purpose = entityType.FindProperty(nameof(CandidateConsent.Purpose));
        Assert.NotNull(purpose);
        Assert.False(purpose.IsNullable);
        Assert.Equal(40, purpose.GetMaxLength());
        Assert.Equal("nvarchar(40)", purpose.GetColumnType());

        var noticeVersion = entityType.FindProperty(nameof(CandidateConsent.NoticeVersion));
        Assert.NotNull(noticeVersion);
        Assert.False(noticeVersion.IsNullable);
        Assert.Equal(30, noticeVersion.GetMaxLength());

        var status = entityType.FindProperty(nameof(CandidateConsent.Status));
        Assert.NotNull(status);
        Assert.False(status.IsNullable);
        Assert.Equal(20, status.GetMaxLength());
        Assert.Equal("nvarchar(20)", status.GetColumnType());

        foreach (var name in new[]
                 {
                     nameof(CandidateConsent.GrantedAt),
                     nameof(CandidateConsent.WithdrawnAt),
                     nameof(CandidateConsent.ExpiresAt),
                     nameof(CandidateConsent.UpdatedAt)
                 })
        {
            var property = entityType.FindProperty(name);
            Assert.NotNull(property);
            Assert.True(property.IsNullable, $"{name} must be nullable.");
            Assert.Equal(3, property.GetPrecision());
        }

        var source = entityType.FindProperty(nameof(CandidateConsent.Source));
        Assert.NotNull(source);
        Assert.True(source.IsNullable);
        Assert.Equal(30, source.GetMaxLength());

        var createdAt = entityType.FindProperty(nameof(CandidateConsent.CreatedAt));
        Assert.NotNull(createdAt);
        Assert.False(createdAt.IsNullable);
        Assert.Equal(3, createdAt.GetPrecision());
    }

    [Fact]
    public void CandidateConsent_HasPurposeVersionStatusAndLifecycleCheckConstraints()
    {
        var entityType = _context.GetService<IDesignTimeModel>()
            .Model
            .FindEntityType(typeof(CandidateConsent));
        Assert.NotNull(entityType);

        var constraints = entityType.GetCheckConstraints().Select(c => c.Name).ToArray();

        Assert.Contains("CK_CandidateConsents_Purpose", constraints);
        Assert.Contains("CK_CandidateConsents_Status", constraints);
        Assert.Contains("CK_CandidateConsents_GrantedAt", constraints);
        Assert.Contains("CK_CandidateConsents_WithdrawnAt", constraints);
        Assert.Contains("CK_CandidateConsents_GrantedBeforeWithdrawn", constraints);
        Assert.Contains("CK_CandidateConsents_ExpiryAfterGrant", constraints);
    }

    [Fact]
    public void CandidateConsent_HasUniquePurposeVersionIndexAndLookupIndexes()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateConsent));
        Assert.NotNull(entityType);

        var uniqueIndex = entityType.GetIndexes()
            .SingleOrDefault(i => i.GetDatabaseName() == "UX_CandidateConsents_Profile_Purpose_NoticeVersion");
        Assert.NotNull(uniqueIndex);
        Assert.True(uniqueIndex.IsUnique);
        Assert.Equal(
            new[]
            {
                nameof(CandidateConsent.CandidateProfileId),
                nameof(CandidateConsent.Purpose),
                nameof(CandidateConsent.NoticeVersion)
            },
            uniqueIndex.Properties.Select(p => p.Name).ToArray());

        var purposeStatusIndex = entityType.GetIndexes()
            .SingleOrDefault(i => i.GetDatabaseName() == "IX_CandidateConsents_Purpose_Status");
        Assert.NotNull(purposeStatusIndex);
        Assert.False(purposeStatusIndex.IsUnique);

        var expiresIndex = entityType.GetIndexes()
            .SingleOrDefault(i => i.GetDatabaseName() == "IX_CandidateConsents_ExpiresAt");
        Assert.NotNull(expiresIndex);
    }

    [Fact]
    public void CandidateConsent_CascadesFromCandidateProfileAndIsRegisteredInAppDbContext()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateConsent));
        Assert.NotNull(entityType);

        var profileFk = entityType.GetForeignKeys()
            .Single(fk => fk.PrincipalEntityType.ClrType == typeof(CandidateProfile));
        Assert.Equal(DeleteBehavior.Cascade, profileFk.DeleteBehavior);

        var dbSetProperty = typeof(AppDbContext).GetProperty(nameof(AppDbContext.CandidateConsents));
        Assert.NotNull(dbSetProperty);
        Assert.Equal(typeof(DbSet<CandidateConsent>), dbSetProperty.PropertyType);
    }

    [Fact]
    public void CandidateProfile_DiscoverabilityStatus_IsExplicitlyConfiguredWithApprovedDefault()
    {
        var entityType = _context.Model.FindEntityType(typeof(CandidateProfile));
        Assert.NotNull(entityType);

        var discoverability = entityType.FindProperty(nameof(CandidateProfile.DiscoverabilityStatus));
        Assert.NotNull(discoverability);
        Assert.False(discoverability.IsNullable);
        Assert.Equal(40, discoverability.GetMaxLength());
        Assert.Equal("nvarchar(40)", discoverability.GetColumnType());
        Assert.Equal(
            CandidateDiscoverability.AppliedJobsOnly.ToString(),
            discoverability.GetDefaultValue()?.ToString());

        var privacyIndex = entityType.GetIndexes()
            .SingleOrDefault(i => i.GetDatabaseName() == "IX_CandidateProfiles_DiscoverabilityStatus");
        Assert.NotNull(privacyIndex);
        Assert.Equal(nameof(CandidateProfile.DiscoverabilityStatus), privacyIndex.Properties.Single().Name);

        var constraints = _context.GetService<IDesignTimeModel>()
            .Model
            .FindEntityType(typeof(CandidateProfile))!
            .GetCheckConstraints()
            .Select(c => c.Name)
            .ToArray();
        Assert.Contains("CK_CandidateProfiles_DiscoverabilityStatus", constraints);
    }

    [Fact]
    public void ConsentAndDiscoverability_ReuseApprovedConceptsWithoutParallelTables()
    {
        // Consent purposes are the five approved privacy purposes.
        Assert.Equal(
            new[]
            {
                "JobApplicationProcessing",
                "EmployerContact",
                "TalentPoolDiscovery",
                "WhatsAppJobAlerts",
                "IdentityVerification"
            },
            Enum.GetNames<CandidateConsentPurpose>());

        // Discoverability is the approved GraphQL CandidateDiscoverability contract.
        Assert.Equal(
            new[] { "Private", "AppliedJobsOnly", "SearchableVerifiedEmployers" },
            Enum.GetNames<CandidateDiscoverability>());

        // Discoverability is owned by CandidateProfiles, so no parallel table/entity may exist.
        var model = _context.Model;
        Assert.Null(model.FindEntityType("IndiaWorks.Domain.E06.CandidateDiscoverability"));
        Assert.DoesNotContain(
            model.GetEntityTypes(),
            e => e.GetTableName() is not null
                 && e.GetTableName()!.Contains("Discoverab", StringComparison.OrdinalIgnoreCase));
    }
}
