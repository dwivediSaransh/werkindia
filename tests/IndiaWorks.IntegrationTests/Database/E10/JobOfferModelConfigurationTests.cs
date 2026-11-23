using System.Linq;
using IndiaWorks.Domain.E10;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E10;

public sealed class JobOfferModelConfigurationTests
{
    private readonly AppDbContext _context;

    public JobOfferModelConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=Test_Metadata_Only;TrustServerCertificate=True;")
            .Options;

        _context = new AppDbContext(options);
    }

    [Fact]
    public void JobOffer_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _context.Model.FindEntityType(typeof(JobOffer));
        Assert.NotNull(entityType);

        Assert.Equal("JobOffer", entityType.GetTableName());
        Assert.Equal("dbo", entityType.GetSchema());
        Assert.Equal(nameof(JobOffer.Id), entityType.FindPrimaryKey()?.Properties.Single().Name);

        AssertRequired(nameof(JobOffer.CandidateApplicationId));
        AssertRequired(nameof(JobOffer.OrganisationId));
        AssertRequired(nameof(JobOffer.CreatedByUserAccountId));
        AssertRequired(nameof(JobOffer.Status));
        AssertRequired(nameof(JobOffer.CreatedAt));

        AssertNullable(nameof(JobOffer.OfferedCompensationJson));
        AssertNullable(nameof(JobOffer.ProposedStartDate));
        AssertNullable(nameof(JobOffer.ExpiresAt));
        AssertNullable(nameof(JobOffer.SentAt));
        AssertNullable(nameof(JobOffer.RespondedAt));
        AssertNullable(nameof(JobOffer.Notes));
        AssertNullable(nameof(JobOffer.UpdatedAt));

        Assert.Equal(JobOffer.MaxStatusLength, entityType.FindProperty(nameof(JobOffer.Status))?.GetMaxLength());
        Assert.Equal(JobOffer.MaxNotesLength, entityType.FindProperty(nameof(JobOffer.Notes))?.GetMaxLength());

        Assert.False(entityType.FindProperty(nameof(JobOffer.Status))?.IsUnicode());

        Assert.Equal(3, entityType.FindProperty(nameof(JobOffer.ExpiresAt))?.GetPrecision());
        Assert.Equal(3, entityType.FindProperty(nameof(JobOffer.SentAt))?.GetPrecision());
        Assert.Equal(3, entityType.FindProperty(nameof(JobOffer.RespondedAt))?.GetPrecision());
        Assert.Equal(3, entityType.FindProperty(nameof(JobOffer.CreatedAt))?.GetPrecision());
        Assert.Equal(3, entityType.FindProperty(nameof(JobOffer.UpdatedAt))?.GetPrecision());

        var appFk = entityType.GetForeignKeys()
            .Single(fk => fk.Properties.Any(p => p.Name == nameof(JobOffer.CandidateApplicationId)));
        Assert.Equal(DeleteBehavior.Restrict, appFk.DeleteBehavior);

        var orgFk = entityType.GetForeignKeys()
            .Single(fk => fk.Properties.Any(p => p.Name == nameof(JobOffer.OrganisationId)));
        Assert.Equal(DeleteBehavior.Restrict, orgFk.DeleteBehavior);

        var userFk = entityType.GetForeignKeys()
            .Single(fk => fk.Properties.Any(p => p.Name == nameof(JobOffer.CreatedByUserAccountId)));
        Assert.Equal(DeleteBehavior.Restrict, userFk.DeleteBehavior);

        var indexes = entityType.GetIndexes().ToList();
        Assert.Contains(indexes, i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(JobOffer.CandidateApplicationId), nameof(JobOffer.Status) }));
        Assert.Contains(indexes, i => i.Properties.Select(p => p.Name).SequenceEqual(new[] { nameof(JobOffer.OrganisationId), nameof(JobOffer.Status) }));
    }

    private void AssertRequired(string propertyName)
    {
        var property = _context.Model.FindEntityType(typeof(JobOffer))?.FindProperty(propertyName);
        Assert.NotNull(property);
        Assert.False(property.IsNullable);
    }

    private void AssertNullable(string propertyName)
    {
        var property = _context.Model.FindEntityType(typeof(JobOffer))?.FindProperty(propertyName);
        Assert.NotNull(property);
        Assert.True(property.IsNullable);
    }
}
