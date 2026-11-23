using IndiaWorks.Domain.E10;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E10;

public sealed class EmployerCandidateRelationshipModelConfigurationTests
{
    private readonly AppDbContext _context;

    public EmployerCandidateRelationshipModelConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=Test_Metadata_Only;TrustServerCertificate=True;")
            .Options;

        _context = new AppDbContext(options);
    }

    [Fact]
    public void EmployerCandidateRelationship_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(EmployerCandidateRelationship));
        Assert.NotNull(entityType);

        Assert.Equal("EmployerCandidateRelationship", entityType.GetTableName());
        Assert.Equal(nameof(EmployerCandidateRelationship.Id), entityType.FindPrimaryKey()?.Properties.Single().Name);

        AssertRequired(nameof(EmployerCandidateRelationship.OrganisationId));
        AssertRequired(nameof(EmployerCandidateRelationship.CandidateProfileId));
        AssertRequired(nameof(EmployerCandidateRelationship.Stage));
        AssertRequired(nameof(EmployerCandidateRelationship.FirstInteractionAt));
        AssertRequired(nameof(EmployerCandidateRelationship.LastInteractionAt));
        AssertRequired(nameof(EmployerCandidateRelationship.DoNotContact));
        AssertRequired(nameof(EmployerCandidateRelationship.CreatedAt));
        AssertRequired(nameof(EmployerCandidateRelationship.UpdatedAt));

        AssertNullable(nameof(EmployerCandidateRelationship.Source));
        AssertNullable(nameof(EmployerCandidateRelationship.OwnerUserAccountId));
        AssertNullable(nameof(EmployerCandidateRelationship.BlockedAt));

        Assert.Equal(30, entityType.FindProperty(nameof(EmployerCandidateRelationship.Stage))?.GetMaxLength());
        Assert.Equal(30, entityType.FindProperty(nameof(EmployerCandidateRelationship.Source))?.GetMaxLength());

        void AssertRequired(string propertyName)
        {
            var property = entityType.FindProperty(propertyName);
            Assert.NotNull(property);
            Assert.False(property.IsNullable);
        }

        void AssertNullable(string propertyName)
        {
            var property = entityType.FindProperty(propertyName);
            Assert.NotNull(property);
            Assert.True(property.IsNullable);
        }
    }

    [Fact]
    public void EmployerCandidateRelationship_HasExpectedIndexes()
    {
        var entityType = _context.Model.FindEntityType(typeof(EmployerCandidateRelationship));
        Assert.NotNull(entityType);

        var uniqueRelIndex = entityType.GetIndexes()
            .SingleOrDefault(index => index.Properties.Select(property => property.Name)
                .SequenceEqual(new[] { nameof(EmployerCandidateRelationship.OrganisationId), nameof(EmployerCandidateRelationship.CandidateProfileId) }));
        Assert.NotNull(uniqueRelIndex);
        Assert.True(uniqueRelIndex.IsUnique);
        Assert.Equal("UQ_EmpCandidateRel", uniqueRelIndex.GetDatabaseName());

        var orgStageIndex = entityType.GetIndexes()
            .SingleOrDefault(index => index.Properties.Select(property => property.Name)
                .SequenceEqual(new[]
                {
                    nameof(EmployerCandidateRelationship.OrganisationId),
                    nameof(EmployerCandidateRelationship.Stage),
                    nameof(EmployerCandidateRelationship.LastInteractionAt)
                }));
        Assert.NotNull(orgStageIndex);
        Assert.Equal("IX_EmpCandidateRel_Org_Stage", orgStageIndex.GetDatabaseName());

        var orgOwnerIndex = entityType.GetIndexes()
            .SingleOrDefault(index => index.Properties.Select(property => property.Name)
                .SequenceEqual(new[]
                {
                    nameof(EmployerCandidateRelationship.OrganisationId),
                    nameof(EmployerCandidateRelationship.OwnerUserAccountId),
                    nameof(EmployerCandidateRelationship.LastInteractionAt)
                }));
        Assert.NotNull(orgOwnerIndex);
        Assert.Equal("IX_EmpCandidateRel_Org_Owner", orgOwnerIndex.GetDatabaseName());

        var orgLastInteractionIndex = entityType.GetIndexes()
            .SingleOrDefault(index => index.Properties.Select(property => property.Name)
                .SequenceEqual(new[]
                {
                    nameof(EmployerCandidateRelationship.OrganisationId),
                    nameof(EmployerCandidateRelationship.LastInteractionAt)
                }));
        Assert.NotNull(orgLastInteractionIndex);
        Assert.Equal("IX_EmpCandidateRel_Org_LastInteraction", orgLastInteractionIndex.GetDatabaseName());
    }

    [Fact]
    public void EmployerCandidateRelationship_DbSet_IsRegisteredInAppDbContext()
    {
        var dbSetProperty = typeof(AppDbContext).GetProperty(nameof(AppDbContext.EmployerCandidateRelationships));
        Assert.NotNull(dbSetProperty);
        Assert.Equal(typeof(DbSet<EmployerCandidateRelationship>), dbSetProperty.PropertyType);
    }
}
