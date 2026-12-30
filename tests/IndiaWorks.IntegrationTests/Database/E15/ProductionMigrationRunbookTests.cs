using System;
using System.IO;
using System.Linq;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E15;

public sealed class ProductionMigrationRunbookTests
{
    private const string CurrentLatestMigration = "20261230181406_IW8_083_JobRequirementMinimums";
    private const string PreviousBaselineMigration = "20261024115843_AddCandidateAccessAndFunnelAnalytics";

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir != null && !File.Exists(System.IO.Path.Combine(dir.FullName, "IndiaWorks.slnx")))
        {
            dir = dir.Parent;
        }
        return dir?.FullName ?? AppContext.BaseDirectory;
    }

    [Fact]
    public void Runbook_And_Operations_Documentation_Files_Exist_And_Are_Populated()
    {
        var repoRoot = FindRepoRoot();
        var runbookPath = System.IO.Path.Combine(repoRoot, "docs", "runbooks", "PRODUCTION_MIGRATION_BACKUP_RESTORE_RUNBOOK.md");
        var operationsPath = System.IO.Path.Combine(repoRoot, "docs", "implementation", "DATABASE_OPERATIONS.md");

        Assert.True(File.Exists(runbookPath), $"Runbook file not found at {runbookPath}");
        Assert.True(File.Exists(operationsPath), $"Operations file not found at {operationsPath}");

        var runbookContent = File.ReadAllText(runbookPath);
        Assert.Contains("Pre-Deploy Backup Protocol", runbookContent);
        Assert.Contains("sp_getapplock", runbookContent);
        Assert.Contains("Rollback vs Forward-Fix Decision Matrix", runbookContent);
        Assert.Contains("Post-Migration Verification Queries", runbookContent);
        Assert.Contains("Emergency Restore Procedure", runbookContent);
    }

    [Fact]
    public void Verification_Queries_Target_Existing_Mapped_Tables()
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=lpc:localhost;Database=IndiaWorks_ModelOnly;Integrated Security=True;TrustServerCertificate=True").Options);
        var mappedTables = context.Model.GetEntityTypes()
            .Select(t => t.GetTableName())
            .Where(name => !string.IsNullOrEmpty(name))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var criticalTablesFromRunbook = new[]
        {
            "JobPostings",
            "CandidateProfiles",
            "Organisations",
            "CandidateSearchProjections",
            "CandidatePaywallEvents",
            "MarketplaceReports",
            "QueryPlanReviewLogs"
        };

        foreach (var table in criticalTablesFromRunbook)
        {
            Assert.True(mappedTables.Contains(table), $"Table {table} referenced in runbook is not in AppDbContext model.");
        }
    }

    [Fact]
    public void Idempotent_Migration_Script_Can_Be_Generated_Without_Errors()
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=lpc:localhost;Database=IndiaWorks_ModelOnly;Integrated Security=True;TrustServerCertificate=True").Options);
        var migrator = context.Database.GetService<IMigrator>();

        var script = migrator.GenerateScript(
            fromMigration: null,
            toMigration: CurrentLatestMigration,
            MigrationsSqlGenerationOptions.Idempotent);

        Assert.NotNull(script);
        Assert.Contains("[__EFMigrationsHistory]", script);
        Assert.Contains("INSERT INTO [__EFMigrationsHistory]", script);
    }

    [Fact]
    public void Controlled_Rollback_Down_Script_Generates_Cleanly()
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer("Server=lpc:localhost;Database=IndiaWorks_ModelOnly;Integrated Security=True;TrustServerCertificate=True").Options);
        var migrator = context.Database.GetService<IMigrator>();

        var rollbackScript = migrator.GenerateScript(
            fromMigration: CurrentLatestMigration,
            toMigration: PreviousBaselineMigration,
            MigrationsSqlGenerationOptions.Default);

        Assert.NotNull(rollbackScript);
        Assert.NotEmpty(rollbackScript);
        Assert.Contains("DROP TABLE", rollbackScript);
    }

    [Fact]
    public void Runbook_Contains_No_Raw_Secrets_Or_Sensitive_Credentials()
    {
        var repoRoot = FindRepoRoot();
        var runbookPath = System.IO.Path.Combine(repoRoot, "docs", "runbooks", "PRODUCTION_MIGRATION_BACKUP_RESTORE_RUNBOOK.md");
        var content = File.ReadAllText(runbookPath);

        Assert.DoesNotContain("Password=", content, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Server=tcp:", content, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Initial Catalog=", content, StringComparison.OrdinalIgnoreCase);
    }
}
