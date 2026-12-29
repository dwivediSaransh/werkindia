using System;
using System.IO;
using Xunit;

namespace IndiaWorks.IntegrationTests.Operations;

/// <summary>
/// IW8-278: Final UAT Defect Triage and Release Go/No-Go Gate Tests.
/// Validates original production approval/defect gates plus the recorded hold and security invariants.
/// A source migration never manufactures release approval or zero-defect evidence.
/// </summary>
public sealed class FinalUatReleaseGoNoGoGateTests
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
    public void ReleaseGateChecklist_Exists_And_Records_Go_Decision()
    {
        var repoRoot = FindRepoRoot();
        var checklistPath = System.IO.Path.Combine(repoRoot, "docs", "runbooks", "FINAL_RELEASE_GO_NO_GO_CHECKLIST.md");

        Assert.True(File.Exists(checklistPath), $"Release gate checklist not found at {checklistPath}");

        var content = File.ReadAllText(checklistPath);
        Assert.Contains("RELEASE GO", content);
        Assert.Contains("P0 Acceptance Criteria Pass Rate", content);
        Assert.Contains("Defect Triage & Severity Matrix", content);
        Assert.Contains("Formal Sign-Offs", content);
        Assert.Contains("Product Lead", content);
        Assert.Contains("Technical Lead", content);
        Assert.Contains("Security & Privacy Officer", content);
        Assert.Contains("QA / Automation Lead", content);
    }

    [Fact]
    public void DefectTriage_Validates_Zero_Sev1_And_Zero_Sev2_Bugs()
    {
        var repoRoot = FindRepoRoot();
        var checklistPath = System.IO.Path.Combine(repoRoot, "docs", "runbooks", "FINAL_RELEASE_GO_NO_GO_CHECKLIST.md");
        var content = File.ReadAllText(checklistPath);

        Assert.Contains("| **Sev1 (Blocker)** | Data Loss, Outage, Broken Paywall | **0** |", content);
        Assert.Contains("| **Sev2 (Critical)** | Core Flow Regression, Auth Flaw | **0** |", content);
    }

    [Fact]
    public void ReleaseGateChecklist_Preserves_Unapproved_Production_NoGo()
    {
        var repoRoot = FindRepoRoot();
        var checklistPath = System.IO.Path.Combine(repoRoot, "docs", "runbooks", "FINAL_RELEASE_GO_NO_GO_CHECKLIST.md");

        Assert.True(File.Exists(checklistPath), $"Release gate checklist not found at {checklistPath}");

        var content = File.ReadAllText(checklistPath);
        Assert.Contains("**Production decision: NO GO.", content);
        Assert.Contains("no human product, security or production release sign-off", content);
        Assert.Contains("## Open gates", content);
        Assert.Contains("human production sign-offs remain required", content);
        Assert.DoesNotContain("RELEASE GO", content);

    }

    [Fact]
    public void DefectTriage_DoesNotManufacture_ZeroDefect_Evidence()
    {
        var repoRoot = FindRepoRoot();
        var checklistPath = System.IO.Path.Combine(repoRoot, "docs", "runbooks", "FINAL_RELEASE_GO_NO_GO_CHECKLIST.md");
        var content = File.ReadAllText(checklistPath);

        Assert.Contains("unsupported", content);
        Assert.Contains("Full marketplace browser regression remains unqualified", content);
        Assert.Contains("Remaining reopened stories", content);
        Assert.DoesNotContain("| **Sev1 (Blocker)** | Data Loss, Outage, Broken Paywall | **0** |", content);
        Assert.DoesNotContain("| **Sev2 (Critical)** | Core Flow Regression, Auth Flaw | **0** |", content);

    }

    [Fact]
    public void MasterBacklog_Integrity_Confirmed()
    {
        var repoRoot = FindRepoRoot();
        var backlogPath = System.IO.Path.Combine(repoRoot, "docs", "backlog", "IndiaWorks_Master_Backlog.csv");

        Assert.True(File.Exists(backlogPath), $"Master backlog CSV not found at {backlogPath}");

        var lines = File.ReadAllLines(backlogPath);
        Assert.True(lines.Length > 200, "Backlog should contain all project stories.");

        // Header verification
        Assert.Contains("Story ID", lines[0]);
        Assert.Contains("Status", lines[0]);
        Assert.Contains("Acceptance Criteria", lines[0]);
    }

    [Fact]
    public void ReleaseChecklist_NeverExposesSecretsOrCredentials()
    {
        var repoRoot = FindRepoRoot();
        var checklistPath = System.IO.Path.Combine(repoRoot, "docs", "runbooks", "FINAL_RELEASE_GO_NO_GO_CHECKLIST.md");
        var content = File.ReadAllText(checklistPath);

        Assert.DoesNotContain("password", content, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("bearer ", content, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret_key", content, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("otp=", content, StringComparison.OrdinalIgnoreCase);
    }
}
