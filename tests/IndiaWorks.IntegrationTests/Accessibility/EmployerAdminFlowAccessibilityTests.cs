using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace IndiaWorks.IntegrationTests.Accessibility;

public sealed class EmployerAdminFlowAccessibilityTests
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
    public void Job_Wizard_Shell_Has_Aria_Live_Regions_And_Alert_Roles()
    {
        var repoRoot = FindRepoRoot();
        var wizardHtml = System.IO.Path.Combine(
            repoRoot,
            "src", "web", "src", "app", "features", "employer",
            "create-angular-employer-job-wizard-shell",
            "create-angular-employer-job-wizard-shell.component.html");

        Assert.True(File.Exists(wizardHtml), $"Wizard shell template not found at {wizardHtml}");

        var content = File.ReadAllText(wizardHtml);
        Assert.Contains("role=\"status\"", content);
        Assert.Contains("aria-live=\"polite\"", content);
        Assert.Contains("role=\"alert\"", content);
        Assert.Contains("aria-hidden=\"true\"", content);
    }

    [Fact]
    public void Candidate_Paywall_Modal_Has_Dialog_Role_And_Accessible_Heading()
    {
        var repoRoot = FindRepoRoot();
        var paywallHtml = System.IO.Path.Combine(
            repoRoot,
            "src", "web", "src", "app", "features", "employer",
            "build-angular-five-candidate-paywall-modal",
            "paywall-modal.component.html");

        Assert.True(File.Exists(paywallHtml), $"Paywall modal template not found at {paywallHtml}");

        var content = File.ReadAllText(paywallHtml);
        Assert.Contains("role=\"dialog\"", content);
        Assert.Contains("aria-modal=\"true\"", content);
        Assert.Contains("aria-labelledby=\"paywall-modal-title\"", content);
        Assert.Contains("role=\"progressbar\"", content);
        Assert.Contains("aria-valuenow", content);
        Assert.Contains("visually-hidden", content);
    }

    [Fact]
    public void Employer_Billing_And_Subscription_Page_Has_Accessible_Headings_And_Buttons()
    {
        var repoRoot = FindRepoRoot();
        var billingDir = System.IO.Path.Combine(
            repoRoot,
            "src", "web", "src", "app", "features", "employer",
            "build-employer-billing-and-subscription-page");

        Assert.True(Directory.Exists(billingDir), $"Billing directory not found at {billingDir}");

        var htmlFiles = Directory.GetFiles(billingDir, "*.html", SearchOption.AllDirectories);
        Assert.NotEmpty(htmlFiles);

        foreach (var file in htmlFiles)
        {
            var content = File.ReadAllText(file);
            Assert.True(content.Contains("<h1") || content.Contains("<h2") || content.Contains("<h3"), $"File {file} missing semantic heading.");
        }
    }

    [Fact]
    public void Employer_Admin_Flows_Contain_Zero_Raw_PII_Or_Secrets()
    {
        var repoRoot = FindRepoRoot();
        var employerDir = System.IO.Path.Combine(repoRoot, "src", "web", "src", "app", "features", "employer");
        var adminDir = System.IO.Path.Combine(repoRoot, "src", "web", "src", "app", "features", "admin");

        var directoriesToCheck = new[] { employerDir, adminDir }.Where(Directory.Exists);

        foreach (var dir in directoriesToCheck)
        {
            var allSourceFiles = Directory.GetFiles(dir, "*.*", SearchOption.AllDirectories)
                .Where(f => f.EndsWith(".ts") || f.EndsWith(".html") || f.EndsWith(".scss"))
                .ToList();

            foreach (var file in allSourceFiles)
            {
                var text = File.ReadAllText(file);
                // Verify no raw Aadhaar number patterns
                Assert.False(Regex.IsMatch(text, @"\b[2-9]{1}[0-9]{3}\s[0-9]{4}\s[0-9]{4}\b"), $"Potential raw Aadhaar found in {file}");
                // Verify no hardcoded secrets or passwords
                Assert.DoesNotContain("Password=secret", text, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public void Admin_Moderation_And_Audit_Flows_Provide_Accessible_Labels()
    {
        var repoRoot = FindRepoRoot();
        var adminDir = System.IO.Path.Combine(repoRoot, "src", "web", "src", "app", "features", "admin");

        if (Directory.Exists(adminDir))
        {
            var htmlFiles = Directory.GetFiles(adminDir, "*.html", SearchOption.AllDirectories);
            foreach (var file in htmlFiles)
            {
                var text = File.ReadAllText(file);
                Assert.DoesNotContain("<button></button>", text.Replace(" ", ""));
            }
        }
    }
}
