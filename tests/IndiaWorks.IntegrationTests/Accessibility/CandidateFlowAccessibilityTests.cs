using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace IndiaWorks.IntegrationTests.Accessibility;

public sealed class CandidateFlowAccessibilityTests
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
    public void Candidate_Flow_Templates_Contain_Accessible_Labels_And_Aria_Attributes()
    {
        var repoRoot = FindRepoRoot();
        var candidateDir = System.IO.Path.Combine(repoRoot, "src", "web", "src", "app", "features", "candidate");

        Assert.True(Directory.Exists(candidateDir), $"Candidate directory not found at {candidateDir}");

        var htmlFiles = Directory.GetFiles(candidateDir, "*.component.html", SearchOption.AllDirectories);
        Assert.NotEmpty(htmlFiles);

        // Check mobile OTP login screen specifically for aria / label standards
        var otpLoginHtml = htmlFiles.FirstOrDefault(f => f.EndsWith("build-candidate-mobile-otp-login-screen.component.html"));
        Assert.NotNull(otpLoginHtml);

        var content = File.ReadAllText(otpLoginHtml);
        Assert.Contains("label for=\"phone\"", content);
        Assert.Contains("label for=\"otp\"", content);
        Assert.Contains("role=\"alert\"", content);
        Assert.Contains("aria-hidden=\"true\"", content);
    }

    [Fact]
    public void Candidate_Job_Cards_Have_Keyboard_Navigation_And_Role_Attributes()
    {
        var repoRoot = FindRepoRoot();
        var jobCardHtml = System.IO.Path.Combine(repoRoot, "src", "web", "src", "app", "features", "candidate", "build-mobile-job-card-component", "build-mobile-job-card-component.component.html");

        Assert.True(File.Exists(jobCardHtml), $"Job card template not found at {jobCardHtml}");

        var content = File.ReadAllText(jobCardHtml);
        Assert.Contains("tabindex=\"0\"", content);
        Assert.Contains("role=\"article\"", content);
        Assert.Contains("aria-label", content);
        Assert.Contains("aria-hidden=\"true\"", content);
    }

    [Fact]
    public void Candidate_Flow_Error_Displays_Use_Live_Regions_Or_Alert_Roles()
    {
        var repoRoot = FindRepoRoot();
        var candidateDir = System.IO.Path.Combine(repoRoot, "src", "web", "src", "app", "features", "candidate");

        var htmlFiles = Directory.GetFiles(candidateDir, "*.component.html", SearchOption.AllDirectories);

        var foundAlertsOrLiveRegions = false;
        foreach (var file in htmlFiles)
        {
            var text = File.ReadAllText(file);
            if (text.Contains("role=\"alert\"") || text.Contains("aria-live="))
            {
                foundAlertsOrLiveRegions = true;
                break;
            }
        }

        Assert.True(foundAlertsOrLiveRegions, "Expected candidate flow templates to provide screen-reader announcements via role='alert' or aria-live.");
    }

    [Fact]
    public void Candidate_Flow_Templates_And_Specs_Contain_Zero_Raw_PII_Or_Secrets()
    {
        var repoRoot = FindRepoRoot();
        var candidateDir = System.IO.Path.Combine(repoRoot, "src", "web", "src", "app", "features", "candidate");

        var allSourceFiles = Directory.GetFiles(candidateDir, "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".ts") || f.EndsWith(".html") || f.EndsWith(".scss"))
            .ToList();

        foreach (var file in allSourceFiles)
        {
            var text = File.ReadAllText(file);
            // Verify no Aadhaar 12-digit number patterns
            Assert.False(Regex.IsMatch(text, @"\b[2-9]{1}[0-9]{3}\s[0-9]{4}\s[0-9]{4}\b"), $"Potential raw Aadhaar found in {file}");
            // Verify no hardcoded production connection strings or passwords
            Assert.DoesNotContain("Password=secret", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Candidate_Mobile_Viewports_Have_Semantic_Heading_Hierarchy()
    {
        var repoRoot = FindRepoRoot();
        var otpLoginHtml = System.IO.Path.Combine(repoRoot, "src", "web", "src", "app", "features", "candidate", "build-candidate-mobile-otp-login-screen", "build-candidate-mobile-otp-login-screen.component.html");

        var content = File.ReadAllText(otpLoginHtml);
        Assert.Contains("<h1>Candidate Login</h1>", content);
    }
}
