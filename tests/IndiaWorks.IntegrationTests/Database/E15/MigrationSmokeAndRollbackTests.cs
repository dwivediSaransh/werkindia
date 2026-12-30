using System;
using System.IO;
using System.Linq;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E15;

public sealed class MigrationSmokeAndRollbackTests
{
    private const string CurrentLatestMigration = "20261230181406_IW8_083_JobRequirementMinimums";
    private const string PreviousBaselineMigration = "20261024115843_AddCandidateAccessAndFunnelAnalytics";

    [Fact]
    public void All_Declared_Migrations_Are_Registered_And_Sequential()
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=lpc:localhost;Database=IndiaWorks_ModelOnly;Integrated Security=True;TrustServerCertificate=True").Options);
        var migrations = context.Database.GetMigrations().ToList();

        Assert.NotEmpty(migrations);
        Assert.True(migrations.Count >= 60, $"Expected at least 60 migrations, found {migrations.Count}");
        Assert.Equal("20260926085848_InitialCreate", migrations[0]);
        Assert.Equal(CurrentLatestMigration, migrations[^1]);
    }

    [Fact]
    public void GenerateScript_Idempotent_Produces_Valid_Migration_Bundle_Ddl()
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=lpc:localhost;Database=IndiaWorks_ModelOnly;Integrated Security=True;TrustServerCertificate=True").Options);
        var migrator = context.Database.GetService<IMigrator>();

        var script = migrator.GenerateScript(
            fromMigration: null,
            toMigration: null,
            MigrationsSqlGenerationOptions.Idempotent);

        Assert.NotNull(script);
        Assert.NotEmpty(script);
        Assert.Contains("CREATE TABLE [__EFMigrationsHistory]", script);
        Assert.Contains("CREATE TABLE [JobPostings]", script);
        Assert.Contains("CREATE TABLE [CandidateProfiles]", script);
        Assert.Contains("CREATE TABLE [analytics].[QueryPlanReviewLogs]", script);
    }

    [Fact]
    public void GenerateScript_Rollback_Produces_Down_Ddl_For_Baseline()
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=lpc:localhost;Database=IndiaWorks_ModelOnly;Integrated Security=True;TrustServerCertificate=True").Options);
        var migrator = context.Database.GetService<IMigrator>();

        var rollbackScript = migrator.GenerateScript(
            fromMigration: CurrentLatestMigration,
            toMigration: PreviousBaselineMigration,
            MigrationsSqlGenerationOptions.Default);

        Assert.NotNull(rollbackScript);
        Assert.NotEmpty(rollbackScript);
        Assert.Contains("DROP TABLE [analytics].[QueryPlanReviewLogs]", rollbackScript);
    }

    [Fact]
    public void Schema_Smoke_All_Core_Domain_Entities_Are_Mapped_In_Model()
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=lpc:localhost;Database=IndiaWorks_ModelOnly;Integrated Security=True;TrustServerCertificate=True").Options);
        var entityTypes = context.Model.GetEntityTypes().Select(e => e.ClrType.Name).ToHashSet();

        // Core entity smoke check across all architecture epics
        var expectedCoreEntities = new[]
        {
            "UserAccount",
            "OtpChallenge",
            "UserSession",
            "Organisation",
            "OrganisationMembership",
            "Geography",
            "Role",
            "Skill",
            "JobPosting",
            "JobSchedule",
            "CandidateProfile",
            "CandidateOccupation",
            "CandidateSearchProjection",
            "CandidatePaywallEvent",
            "OrganisationCandidateUnlock",
            "PromotionProduct",
            "JobPromotion",
            "JobModerationReview",
            "CandidateOrganisationBlock",
            "MarketplaceReport",
            "QueryPlanReviewLog"
        };

        foreach (var expected in expectedCoreEntities)
        {
            Assert.True(entityTypes.Contains(expected), $"Expected entity '{expected}' to be mapped in AppDbContext model.");
        }
    }

    [Fact]
    public void Rollback_To_Unknown_Migration_Throws_InvalidOperationException()
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=lpc:localhost;Database=IndiaWorks_ModelOnly;Integrated Security=True;TrustServerCertificate=True").Options);
        var migrator = context.Database.GetService<IMigrator>();

        Assert.Throws<InvalidOperationException>(() =>
            migrator.GenerateScript(
                fromMigration: "NonExistentMigration_99999999",
                toMigration: "NonExistentMigration_00000000",
                MigrationsSqlGenerationOptions.Default));
    }
}
