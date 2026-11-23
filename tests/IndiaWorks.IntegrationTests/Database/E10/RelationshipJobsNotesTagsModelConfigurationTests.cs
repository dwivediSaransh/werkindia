using IndiaWorks.Domain.E10;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E10;

public sealed class RelationshipJobsNotesTagsModelConfigurationTests
{
    private readonly AppDbContext _context;

    public RelationshipJobsNotesTagsModelConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=Test_Metadata_Only;TrustServerCertificate=True;")
            .Options;

        _context = new AppDbContext(options);
    }

    [Fact]
    public void RelationshipJob_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(EmployerCandidateRelationshipJob));
        Assert.NotNull(entityType);

        Assert.Equal("EmployerCandidateRelationshipJob", entityType.GetTableName());
        var keyProps = entityType.FindPrimaryKey()?.Properties.Select(p => p.Name).ToArray();
        Assert.Equal(new[] { nameof(EmployerCandidateRelationshipJob.EmployerCandidateRelationshipId), nameof(EmployerCandidateRelationshipJob.JobPostingId) }, keyProps);

        Assert.False(entityType.FindProperty(nameof(EmployerCandidateRelationshipJob.LinkedAt))?.IsNullable);
        Assert.True(entityType.FindProperty(nameof(EmployerCandidateRelationshipJob.CandidateApplicationId))?.IsNullable);
    }

    [Fact]
    public void CandidateNote_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(EmployerCandidateNote));
        Assert.NotNull(entityType);

        Assert.Equal("EmployerCandidateNote", entityType.GetTableName());
        Assert.Equal(nameof(EmployerCandidateNote.Id), entityType.FindPrimaryKey()?.Properties.Single().Name);

        Assert.False(entityType.FindProperty(nameof(EmployerCandidateNote.EmployerCandidateRelationshipId))?.IsNullable);
        Assert.False(entityType.FindProperty(nameof(EmployerCandidateNote.AuthorUserAccountId))?.IsNullable);
        Assert.False(entityType.FindProperty(nameof(EmployerCandidateNote.Note))?.IsNullable);
        Assert.Equal(2000, entityType.FindProperty(nameof(EmployerCandidateNote.Note))?.GetMaxLength());
        Assert.False(entityType.FindProperty(nameof(EmployerCandidateNote.CreatedAt))?.IsNullable);

        var noteRelCreatedIndex = entityType.GetIndexes().SingleOrDefault(i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(EmployerCandidateNote.EmployerCandidateRelationshipId), nameof(EmployerCandidateNote.CreatedAt) }));
        Assert.NotNull(noteRelCreatedIndex);
        Assert.Equal("IX_EmpCandidateNote_Rel_Created", noteRelCreatedIndex.GetDatabaseName());
    }

    [Fact]
    public void CandidateTag_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(EmployerCandidateTag));
        Assert.NotNull(entityType);

        Assert.Equal("EmployerCandidateTag", entityType.GetTableName());
        Assert.Equal(nameof(EmployerCandidateTag.Id), entityType.FindPrimaryKey()?.Properties.Single().Name);

        Assert.False(entityType.FindProperty(nameof(EmployerCandidateTag.OrganisationId))?.IsNullable);
        Assert.False(entityType.FindProperty(nameof(EmployerCandidateTag.Name))?.IsNullable);
        Assert.Equal(80, entityType.FindProperty(nameof(EmployerCandidateTag.Name))?.GetMaxLength());
        Assert.False(entityType.FindProperty(nameof(EmployerCandidateTag.CreatedAt))?.IsNullable);

        var uniqueIndex = entityType.GetIndexes().SingleOrDefault(i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(EmployerCandidateTag.OrganisationId), nameof(EmployerCandidateTag.Name) }));
        Assert.NotNull(uniqueIndex);
        Assert.True(uniqueIndex.IsUnique);
        Assert.Equal("UQ_EmpCandidateTag", uniqueIndex.GetDatabaseName());
    }

    [Fact]
    public void CandidateTagAssignment_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(EmployerCandidateTagAssignment));
        Assert.NotNull(entityType);

        Assert.Equal("EmployerCandidateTagAssignment", entityType.GetTableName());
        var keyProps = entityType.FindPrimaryKey()?.Properties.Select(p => p.Name).ToArray();
        Assert.Equal(new[] { nameof(EmployerCandidateTagAssignment.EmployerCandidateRelationshipId), nameof(EmployerCandidateTagAssignment.EmployerCandidateTagId) }, keyProps);

        Assert.False(entityType.FindProperty(nameof(EmployerCandidateTagAssignment.AssignedByUserAccountId))?.IsNullable);
        Assert.False(entityType.FindProperty(nameof(EmployerCandidateTagAssignment.AssignedAt))?.IsNullable);
    }

    [Fact]
    public void AllEntities_DbSets_AreRegisteredInAppDbContext()
    {
        Assert.NotNull(typeof(AppDbContext).GetProperty(nameof(AppDbContext.EmployerCandidateRelationshipJobs)));
        Assert.NotNull(typeof(AppDbContext).GetProperty(nameof(AppDbContext.EmployerCandidateNotes)));
        Assert.NotNull(typeof(AppDbContext).GetProperty(nameof(AppDbContext.EmployerCandidateTags)));
        Assert.NotNull(typeof(AppDbContext).GetProperty(nameof(AppDbContext.EmployerCandidateTagAssignments)));
    }
}
