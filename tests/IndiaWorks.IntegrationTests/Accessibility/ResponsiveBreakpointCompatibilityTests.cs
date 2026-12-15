using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace IndiaWorks.IntegrationTests.Accessibility;

public sealed class ResponsiveBreakpointCompatibilityTests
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
    public void Html_Index_Has_Mobile_Viewport_Meta_Tag()
    {
        var repoRoot = FindRepoRoot();
        var indexPath = System.IO.Path.Combine(repoRoot, "src", "web", "src", "index.html");

        Assert.True(File.Exists(indexPath), $"index.html not found at {indexPath}");

        var content = File.ReadAllText(indexPath);
        Assert.Contains("name=\"viewport\"", content);
        Assert.Contains("content=\"width=device-width, initial-scale=1\"", content);
    }

    [Fact]
    public void Global_Styles_Define_Standard_Mobile_Tablet_Desktop_Breakpoints()
    {
        var repoRoot = FindRepoRoot();
        var stylesPath = System.IO.Path.Combine(repoRoot, "src", "web", "src", "styles.scss");

        Assert.True(File.Exists(stylesPath), $"styles.scss not found at {stylesPath}");

        var content = File.ReadAllText(stylesPath);
        Assert.Contains("$breakpoint-mobile", content);
        Assert.Contains("$breakpoint-tablet", content);
        Assert.Contains("min-height: 44px", content);
        Assert.Contains("responsive-container", content);
        Assert.Contains("overflow-x: hidden", content);
    }

    [Fact]
    public void Candidate_And_Employer_SCSS_Files_Contain_Responsive_Media_Queries()
    {
        var repoRoot = FindRepoRoot();
        var appDir = System.IO.Path.Combine(repoRoot, "src", "web", "src", "app", "features");

        var scssFiles = Directory.GetFiles(appDir, "*.scss", SearchOption.AllDirectories);
        Assert.NotEmpty(scssFiles);

        var filesWithMediaQueries = scssFiles.Count(f =>
        {
            var text = File.ReadAllText(f);
            return text.Contains("@media") || text.Contains("mobile") || text.Contains("breakpoint");
        });

        Assert.True(filesWithMediaQueries >= 10, $"Expected at least 10 stylesheets with responsive rules, found {filesWithMediaQueries}");
    }

    [Fact]
    public void Responsive_Templates_Expose_Zero_Raw_PII_Or_Secrets()
    {
        var repoRoot = FindRepoRoot();
        var webSrcDir = System.IO.Path.Combine(repoRoot, "src", "web", "src");

        var allHtmlFiles = Directory.GetFiles(webSrcDir, "*.html", SearchOption.AllDirectories);

        foreach (var file in allHtmlFiles)
        {
            var text = File.ReadAllText(file);
            Assert.False(Regex.IsMatch(text, @"\b[2-9]{1}[0-9]{3}\s[0-9]{4}\s[0-9]{4}\b"), $"Potential raw Aadhaar found in {file}");
            Assert.DoesNotContain("Password=", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void Touch_Targets_Have_Minimum_Dimension_Classes()
    {
        var repoRoot = FindRepoRoot();
        var stylesPath = System.IO.Path.Combine(repoRoot, "src", "web", "src", "styles.scss");

        var content = File.ReadAllText(stylesPath);
        Assert.Contains(".touch-target-min", content);
    }
}
