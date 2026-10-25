using System;
using System.IO;
using Xunit;

namespace IndiaWorks.IntegrationTests.Operations;

/// <summary>
/// IW8-277: Production Deployment and Smoke-Test Checklist Tests.
/// Validates ordered deployment sequence, feature flags, smoke check coverage,
/// rollback triggers, and secret protection invariants.
/// </summary>
public sealed class ProductionDeploymentSmokeChecklistTests
{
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
    public void DeploymentRunbook_And_Operations_Documentation_Files_Exist()
    {
        var repoRoot = FindRepoRoot();
        var runbookPath = System.IO.Path.Combine(repoRoot, "docs", "runbooks", "PRODUCTION_DEPLOYMENT_SMOKE_TEST_CHECKLIST.md");
        var operationsPath = System.IO.Path.Combine(repoRoot, "docs", "implementation", "DEPLOYMENT_AND_ROLLBACK_OPERATIONS.md");

        Assert.True(File.Exists(runbookPath), $"Runbook file not found at {runbookPath}");
        Assert.True(File.Exists(operationsPath), $"Operations file not found at {operationsPath}");

        var runbookContent = File.ReadAllText(runbookPath);
        Assert.Contains("Pre-Deployment Stage Gate", runbookContent);
        Assert.Contains("Ordered Deployment Sequence", runbookContent);
        Assert.Contains("Stage 1: Database Migration", runbookContent);
        Assert.Contains("Stage 2: Backend API", runbookContent);
        Assert.Contains("Stage 3: Frontend Web Application", runbookContent);
        Assert.Contains("Stage 4: Background Workers", runbookContent);
        Assert.Contains("Post-Deployment Smoke-Test Checklist", runbookContent);
        Assert.Contains("Rollback Triggers & Automated Safe Rollback Procedure", runbookContent);
    }

    [Fact]
    public void DeploymentRunbook_References_Standard_Health_And_Readiness_Endpoints()
    {
        var repoRoot = FindRepoRoot();
        var runbookPath = System.IO.Path.Combine(repoRoot, "docs", "runbooks", "PRODUCTION_DEPLOYMENT_SMOKE_TEST_CHECKLIST.md");
        var content = File.ReadAllText(runbookPath);

        Assert.Contains("GET /health", content);
        Assert.Contains("GET /ready", content);
        Assert.Contains("GET /health/ready", content);
        Assert.Contains("POST /graphql", content);
    }

    [Fact]
    public void DeploymentRunbook_Defines_Explicit_Rollback_Thresholds()
    {
        var repoRoot = FindRepoRoot();
        var runbookPath = System.IO.Path.Combine(repoRoot, "docs", "runbooks", "PRODUCTION_DEPLOYMENT_SMOKE_TEST_CHECKLIST.md");
        var content = File.ReadAllText(runbookPath);

        Assert.Contains("2.0%", content); // 5xx error rate threshold
        Assert.Contains("1500 ms", content); // P95 latency threshold
        Assert.Contains("180 seconds", content); // worker stall threshold
        Assert.Contains("expand-and-contract", content);
    }

    [Fact]
    public void DeploymentDocumentation_NeverExposesSecretsOrCredentials()
    {
        var repoRoot = FindRepoRoot();
        var runbookPath = System.IO.Path.Combine(repoRoot, "docs", "runbooks", "PRODUCTION_DEPLOYMENT_SMOKE_TEST_CHECKLIST.md");
        var operationsPath = System.IO.Path.Combine(repoRoot, "docs", "implementation", "DEPLOYMENT_AND_ROLLBACK_OPERATIONS.md");

        var combined = File.ReadAllText(runbookPath) + "\n" + File.ReadAllText(operationsPath);

        Assert.DoesNotContain("Password=", combined, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("client_secret=", combined, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SecretAccessKey=", combined, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("bearer ey", combined, StringComparison.OrdinalIgnoreCase);
    }
}
