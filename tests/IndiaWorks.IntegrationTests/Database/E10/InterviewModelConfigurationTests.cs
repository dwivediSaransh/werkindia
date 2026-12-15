using System.Linq;
using IndiaWorks.Domain.E10;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E10;

public sealed class InterviewModelConfigurationTests
{
    private readonly AppDbContext _context;

    public InterviewModelConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=Test_Metadata_Only;TrustServerCertificate=True;")
            .Options;

        _context = new AppDbContext(options);
    }

    [Fact]
    public void Interview_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(Interview));
        Assert.NotNull(entityType);

        Assert.Equal("Interview", entityType.GetTableName());
        Assert.Equal("dbo", entityType.GetSchema());
        Assert.Equal(nameof(Interview.Id), entityType.FindPrimaryKey()?.Properties.Single().Name);

        AssertRequired(nameof(Interview.CandidateApplicationId));
        AssertRequired(nameof(Interview.OrganisationId));
        AssertRequired(nameof(Interview.ScheduledByUserAccountId));
        AssertRequired(nameof(Interview.InterviewType));
        AssertRequired(nameof(Interview.ScheduledStartAt));
        AssertRequired(nameof(Interview.Status));
        AssertRequired(nameof(Interview.CreatedAt));

        AssertNullable(nameof(Interview.ScheduledEndAt));
        AssertNullable(nameof(Interview.TimeZoneId));
        AssertNullable(nameof(Interview.LocationText));
        AssertNullable(nameof(Interview.MeetingUrlEncrypted));
        AssertNullable(nameof(Interview.Outcome));
        AssertNullable(nameof(Interview.Notes));
        AssertNullable(nameof(Interview.UpdatedAt));

        Assert.Equal(Interview.MaxInterviewTypeLength, entityType.FindProperty(nameof(Interview.InterviewType))?.GetMaxLength());
        Assert.Equal(Interview.MaxStatusLength, entityType.FindProperty(nameof(Interview.Status))?.GetMaxLength());
        Assert.Equal(Interview.MaxTimeZoneIdLength, entityType.FindProperty(nameof(Interview.TimeZoneId))?.GetMaxLength());
        Assert.Equal(Interview.MaxLocationTextLength, entityType.FindProperty(nameof(Interview.LocationText))?.GetMaxLength());
        Assert.Equal(Interview.MaxOutcomeLength, entityType.FindProperty(nameof(Interview.Outcome))?.GetMaxLength());
        Assert.Equal(Interview.MaxNotesLength, entityType.FindProperty(nameof(Interview.Notes))?.GetMaxLength());

        Assert.False(entityType.FindProperty(nameof(Interview.InterviewType))?.IsUnicode());
        Assert.False(entityType.FindProperty(nameof(Interview.Status))?.IsUnicode());
        Assert.False(entityType.FindProperty(nameof(Interview.TimeZoneId))?.IsUnicode());
        Assert.False(entityType.FindProperty(nameof(Interview.Outcome))?.IsUnicode());

        Assert.Equal(3, entityType.FindProperty(nameof(Interview.ScheduledStartAt))?.GetPrecision());
        Assert.Equal(3, entityType.FindProperty(nameof(Interview.ScheduledEndAt))?.GetPrecision());
        Assert.Equal(3, entityType.FindProperty(nameof(Interview.CreatedAt))?.GetPrecision());
        Assert.Equal(3, entityType.FindProperty(nameof(Interview.UpdatedAt))?.GetPrecision());

        // Foreign keys with Restrict
        var appFk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.Properties.Any(p => p.Name == nameof(Interview.CandidateApplicationId)));
        Assert.NotNull(appFk);
        Assert.Equal(DeleteBehavior.Restrict, appFk.DeleteBehavior);

        var orgFk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.Properties.Any(p => p.Name == nameof(Interview.OrganisationId)));
        Assert.NotNull(orgFk);
        Assert.Equal(DeleteBehavior.Restrict, orgFk.DeleteBehavior);

        var userFk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.Properties.Any(p => p.Name == nameof(Interview.ScheduledByUserAccountId)));
        Assert.NotNull(userFk);
        Assert.Equal(DeleteBehavior.Restrict, userFk.DeleteBehavior);

        // Required indexes
        var appStartIndex = entityType.GetIndexes()
            .FirstOrDefault(i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(Interview.CandidateApplicationId), nameof(Interview.ScheduledStartAt) }));
        Assert.NotNull(appStartIndex);
        Assert.Equal("IX_Interview_App_Start", appStartIndex.GetDatabaseName());

        var orgStartIndex = entityType.GetIndexes()
            .FirstOrDefault(i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(Interview.OrganisationId), nameof(Interview.ScheduledStartAt) }));
        Assert.NotNull(orgStartIndex);
        Assert.Equal("IX_Interview_Org_Start", orgStartIndex.GetDatabaseName());

        var orgStatusIndex = entityType.GetIndexes()
            .FirstOrDefault(i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(Interview.OrganisationId), nameof(Interview.Status) }));
        Assert.NotNull(orgStatusIndex);
        Assert.Equal("IX_Interview_Org_Status", orgStatusIndex.GetDatabaseName());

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
}
