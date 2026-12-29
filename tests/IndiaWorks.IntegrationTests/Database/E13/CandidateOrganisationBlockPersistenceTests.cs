using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E13;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace IndiaWorks.IntegrationTests.Database.E13;

public sealed class CandidateOrganisationBlockPersistenceTests(SqlServerContainerFixture database) : IClassFixture<SqlServerContainerFixture>
{
    [Fact]
    public void Model_UsesUniquePairAndRestrictiveForeignKeys()
    {
        using var context = CreateContext(
            "Server=127.0.0.1;Database=Test_Metadata_Only;TrustServerCertificate=True;");
        var entity = context.Model.FindEntityType(typeof(CandidateOrganisationBlock));

        Assert.NotNull(entity);
        Assert.Equal("CandidateOrganisationBlocks", entity.GetTableName());

        var uniquePair = entity.GetIndexes().Single(index => index.IsUnique);
        Assert.Equal(
            [nameof(CandidateOrganisationBlock.OrganisationId), nameof(CandidateOrganisationBlock.CandidateProfileId)],
            uniquePair.Properties.Select(property => property.Name));

        Assert.Equal(3, entity.GetForeignKeys().Count());
        Assert.All(entity.GetForeignKeys(), foreignKey =>
            Assert.Equal(DeleteBehavior.Restrict, foreignKey.DeleteBehavior));
    }

    [Fact]
    public async Task EmptyDatabase_MigratesAndRejectsDuplicatePairAndMissingForeignKey()
    {
        await using var context = CreateContext(database.ConnectionString);
        await context.Database.MigrateAsync();

        var actor = UserAccount.Create("Candidate");
        var organisation = Organisation.Create("Example Organisation");
        var candidate = CandidateProfile.Create(actor.Id, "Candidate");
        context.AddRange(actor, organisation, candidate);
        await context.SaveChangesAsync();

        context.CandidateOrganisationBlocks.Add(CandidateOrganisationBlock.Create(
            organisation.Id, candidate.Id, actor.Id, "Safety boundary"));
        await context.SaveChangesAsync();

        context.CandidateOrganisationBlocks.Add(CandidateOrganisationBlock.Create(
            organisation.Id, candidate.Id, actor.Id, "Duplicate"));
        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        context.ChangeTracker.Clear();

        context.CandidateOrganisationBlocks.Add(CandidateOrganisationBlock.Create(
            organisation.Id, Guid.NewGuid(), actor.Id, "Missing candidate"));
        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    private static AppDbContext CreateContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new AppDbContext(options);
    }
}
