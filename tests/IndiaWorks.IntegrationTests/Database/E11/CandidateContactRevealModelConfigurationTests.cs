using System;
using System.Linq;
using System.Threading.Tasks;
using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E11;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.Infrastructure.Persistence.Configurations.E11;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E11;

public sealed class CandidateContactRevealModelConfigurationTests
{
    private const string CleanDatabaseName = "IndiaWorks_Test_IW8_220";
    private readonly AppDbContext _metadataContext;

    public CandidateContactRevealModelConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=Test_Metadata_Only;TrustServerCertificate=True;")
            .Options;

        _metadataContext = new AppDbContext(options);
    }

    [Fact]
    public void CandidateContactReveal_ModelConfiguration_MatchesSchemaRequirements()
    {
        var entityType = _metadataContext.Model.FindEntityType(typeof(CandidateContactReveal));
        Assert.NotNull(entityType);

        Assert.Equal("CandidateContactReveal", entityType.GetTableName());
        Assert.Equal("dbo", entityType.GetSchema());
        Assert.Equal(nameof(CandidateContactReveal.Id), entityType.FindPrimaryKey()?.Properties.Single().Name);

        AssertRequired(entityType, nameof(CandidateContactReveal.OrganisationId));
        AssertRequired(entityType, nameof(CandidateContactReveal.EmployerUserAccountId));
        AssertRequired(entityType, nameof(CandidateContactReveal.CandidateProfileId));
        AssertRequired(entityType, nameof(CandidateContactReveal.RevealScope));
        AssertRequired(entityType, nameof(CandidateContactReveal.Reason));
        AssertRequired(entityType, nameof(CandidateContactReveal.IdempotencyKey));
        AssertRequired(entityType, nameof(CandidateContactReveal.RevealedAt));

        AssertNullable(entityType, nameof(CandidateContactReveal.JobPostingId));
        AssertNullable(entityType, nameof(CandidateContactReveal.EntitlementUsageEventId));

        var revealScopeProp = entityType.FindProperty(nameof(CandidateContactReveal.RevealScope))!;
        Assert.Equal(CandidateContactReveal.MaxRevealScopeLength, revealScopeProp.GetMaxLength());
        Assert.False(revealScopeProp.IsUnicode());
        Assert.Equal(CandidateContactRevealScope.PhoneEmail, revealScopeProp.GetDefaultValue());

        var reasonProp = entityType.FindProperty(nameof(CandidateContactReveal.Reason))!;
        Assert.Equal(CandidateContactReveal.MaxReasonLength, reasonProp.GetMaxLength());
        Assert.Equal(CandidateContactRevealReason.RecruitmentOutreach, reasonProp.GetDefaultValue());

        var idempotencyProp = entityType.FindProperty(nameof(CandidateContactReveal.IdempotencyKey))!;
        Assert.Equal(CandidateContactReveal.MaxIdempotencyKeyLength, idempotencyProp.GetMaxLength());
        Assert.False(idempotencyProp.IsUnicode());

        var revealedAtProp = entityType.FindProperty(nameof(CandidateContactReveal.RevealedAt))!;
        Assert.Equal(3, revealedAtProp.GetPrecision());

        // Foreign keys must use Restrict to preserve auditable history
        var fks = entityType.GetForeignKeys().ToList();
        Assert.Equal(5, fks.Count);
        Assert.All(fks, fk => Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior));

        // Unique & lookup indexes
        var indexes = entityType.GetIndexes().ToList();
        var uniqueIdempotencyIdx = indexes.SingleOrDefault(i => i.GetDatabaseName() == "UQ_Reveal_Idempotency");
        Assert.NotNull(uniqueIdempotencyIdx);
        Assert.True(uniqueIdempotencyIdx.IsUnique);
        Assert.Equal(
            new[] { nameof(CandidateContactReveal.OrganisationId), nameof(CandidateContactReveal.IdempotencyKey) },
            uniqueIdempotencyIdx.Properties.Select(p => p.Name).ToArray());

        var orgTimeIdx = indexes.SingleOrDefault(i => i.GetDatabaseName() == "IX_Reveal_Org_Time");
        Assert.NotNull(orgTimeIdx);
        Assert.Equal(
            new[] { nameof(CandidateContactReveal.OrganisationId), nameof(CandidateContactReveal.RevealedAt) },
            orgTimeIdx.Properties.Select(p => p.Name).ToArray());

        var orgCandidateIdx = indexes.SingleOrDefault(i => i.GetDatabaseName() == "IX_Reveal_Org_Candidate");
        Assert.NotNull(orgCandidateIdx);

        // Check constraint
        var designEntityType = _metadataContext.GetService<IDesignTimeModel>()
            .Model
            .FindEntityType(typeof(CandidateContactReveal))!;
        var checkConstraints = designEntityType.GetCheckConstraints().Select(c => c.Name).ToArray();
        Assert.Contains("CK_CandidateContactReveal_RevealScope", checkConstraints);

        // Registered DbSet
        var dbSetProp = typeof(AppDbContext).GetProperty(nameof(AppDbContext.CandidateContactReveals));
        Assert.NotNull(dbSetProp);
        Assert.Equal(typeof(DbSet<CandidateContactReveal>), dbSetProp.PropertyType);
    }

    [Fact]
    public async Task CleanSqlServer_MigrationApplies_PersistsReveal_And_RejectsConstraintViolations()
    {
        await EnsureCleanEmptyDatabaseAsync(CleanDatabaseName);
        var connectionString = $"Server=localhost;Database={CleanDatabaseName};Trusted_Connection=True;TrustServerCertificate=True;";
        var previousConnectionString = Environment.GetEnvironmentVariable("ConnectionStrings__IndiaWorksDb");
        Environment.SetEnvironmentVariable("ConnectionStrings__IndiaWorksDb", connectionString);

        var context = new AppDbContextDesignTimeFactory().CreateDbContext([]);

        try
        {
            await context.Database.MigrateAsync();

            var employerUser = UserAccount.Create($"employer-{Guid.NewGuid():N}");
            var candidateUser = UserAccount.Create($"candidate-{Guid.NewGuid():N}");
            context.UserAccounts.AddRange(employerUser, candidateUser);
            await context.SaveChangesAsync();

            var organisation = Organisation.Create("Apex Logistics Pvt Ltd");
            context.Organisations.Add(organisation);

            var candidateProfile = CandidateProfile.Create(candidateUser.Id, "Candidate Suresh");
            candidateProfile.SetDiscoverability(CandidateDiscoverability.SearchableVerifiedEmployers);
            context.CandidateProfiles.Add(candidateProfile);
            await context.SaveChangesAsync();

            var grantedAt = new DateTime(2026, 10, 14, 8, 0, 0, DateTimeKind.Utc);
            var consent = CandidateConsent.Create(candidateProfile.Id, CandidateConsentPurpose.EmployerContact, "2026-10");
            consent.Grant(grantedAt);
            context.CandidateConsents.Add(consent);

            var unlock = OrganisationCandidateUnlock.Create(organisation.Id, candidateProfile.Id, UnlockSource.FreeAllowance);
            context.OrganisationCandidateUnlocks.Add(unlock);

            var job = JobPosting.Create(organisation.Id, "Fleet Supervisor", "Manage regional fleet operations", EngagementMode.FullTime);
            context.JobPostings.Add(job);
            await context.SaveChangesAsync();

            var repo = new EfCandidateContactRevealRepository(context);
            var service = new CandidateContactRevealAccessService(repo);

            var accessResult = await service.RevealContactAsync(new CandidateContactRevealAccessRequest(
                OrganisationId: organisation.Id,
                EmployerUserAccountId: employerUser.Id,
                CandidateProfileId: candidateProfile.Id,
                IdempotencyKey: "sql-reveal-001",
                CandidateProfile: candidateProfile,
                EmployerContactConsent: consent,
                CandidateUnlock: unlock,
                JobPostingId: job.Id,
                RevealScope: CandidateContactRevealScope.PhoneEmail,
                Reason: CandidateContactRevealReason.InterviewCoordination));

            Assert.True(accessResult.IsAllowed);
            Assert.NotNull(accessResult.Reveal);

            var persisted = await context.CandidateContactReveals
                .AsNoTracking()
                .SingleAsync(x => x.Id == accessResult.Reveal!.Id);
            Assert.Equal(organisation.Id, persisted.OrganisationId);
            Assert.Equal(employerUser.Id, persisted.EmployerUserAccountId);
            Assert.Equal(candidateProfile.Id, persisted.CandidateProfileId);
            Assert.Equal(job.Id, persisted.JobPostingId);
            Assert.Equal(CandidateContactRevealReason.InterviewCoordination, persisted.Reason);

            // Constraint violation 1: duplicate (OrganisationId, IdempotencyKey)
            var duplicateKeyReveal = CandidateContactReveal.Create(
                organisation.Id,
                employerUser.Id,
                candidateProfile.Id,
                "sql-reveal-001");
            context.CandidateContactReveals.Add(duplicateKeyReveal);
            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
            context.Entry(duplicateKeyReveal).State = EntityState.Detached;

            // Constraint violation 2: invalid foreign key (unknown CandidateProfileId)
            var invalidFkReveal = CandidateContactReveal.Create(
                organisation.Id,
                employerUser.Id,
                Guid.NewGuid(),
                "sql-reveal-invalid-fk");
            context.CandidateContactReveals.Add(invalidFkReveal);
            await Assert.ThrowsAnyAsync<DbUpdateException>(() => context.SaveChangesAsync());
            context.Entry(invalidFkReveal).State = EntityState.Detached;
        }
        finally
        {
            await context.DisposeAsync();
            await ForceDropDatabaseAsync(CleanDatabaseName);
            Environment.SetEnvironmentVariable("ConnectionStrings__IndiaWorksDb", previousConnectionString);
        }
    }

    private static void AssertRequired(IEntityType entityType, string propertyName)
    {
        var property = entityType.FindProperty(propertyName);
        Assert.NotNull(property);
        Assert.False(property.IsNullable);
    }

    private static void AssertNullable(IEntityType entityType, string propertyName)
    {
        var property = entityType.FindProperty(propertyName);
        Assert.NotNull(property);
        Assert.True(property.IsNullable);
    }

    private static async Task EnsureCleanEmptyDatabaseAsync(string databaseName)
    {
        try
        {
            SqlConnection.ClearAllPools();
            var masterConnString = "Server=localhost;Database=master;Trusted_Connection=True;TrustServerCertificate=True;";
            await using var conn = new SqlConnection(masterConnString);
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $@"
                IF EXISTS (SELECT 1 FROM sys.databases WHERE name = '{databaseName}')
                BEGIN
                    ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{databaseName}];
                END
                CREATE DATABASE [{databaseName}];";
            await cmd.ExecuteNonQueryAsync();
        }
        catch
        {
            // Best effort setup against local SQL Server
        }
    }

    private static async Task ForceDropDatabaseAsync(string databaseName)
    {
        try
        {
            SqlConnection.ClearAllPools();
            var masterConnString = "Server=localhost;Database=master;Trusted_Connection=True;TrustServerCertificate=True;";
            await using var conn = new SqlConnection(masterConnString);
            await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $@"
                IF EXISTS (SELECT 1 FROM sys.databases WHERE name = '{databaseName}')
                BEGIN
                    ALTER DATABASE [{databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{databaseName}];
                END";
            await cmd.ExecuteNonQueryAsync();
        }
        catch
        {
            // Best effort cleanup against local SQL Server
        }
    }
}
