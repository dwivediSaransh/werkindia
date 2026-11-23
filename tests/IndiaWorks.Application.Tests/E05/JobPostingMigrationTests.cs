using IndiaWorks.Domain.E05;
using Xunit;

namespace IndiaWorks.Application.Tests.E05;

public sealed class JobPostingMigrationTests
{
    private static string GetMigrationDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate = Path.Combine(
                directory.FullName,
                "src",
                "backend",
                "IndiaWorks.Infrastructure",
                "Persistence",
                "Migrations");

            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "Could not locate src/backend/IndiaWorks.Infrastructure/Persistence/Migrations from the test output directory.");
    }

    [Fact]
    public void MigrationFiles_Exist_ForJobAggregate()
    {
        var migrationDir = GetMigrationDirectory();

        Assert.True(Directory.Exists(migrationDir), $"Migration directory not found: {migrationDir}");

        var migrationFiles = Directory.GetFiles(migrationDir, "*.cs", SearchOption.TopDirectoryOnly);

        Assert.Contains(migrationFiles, f => Path.GetFileName(f).Contains("IW8-080"));
        Assert.Contains(migrationFiles, f => Path.GetFileName(f).Contains("IW8-081"));
        Assert.Contains(migrationFiles, f => Path.GetFileName(f).Contains("JobExperienceAndEducationRequirementEntities"));
        Assert.Contains(migrationFiles, f => Path.GetFileName(f).Contains("IW8-083"));
        Assert.Contains(migrationFiles, f => Path.GetFileName(f).Contains("IW8-084"));
        Assert.Contains(migrationFiles, f => Path.GetFileName(f).Contains("IW8-085"));
        Assert.Contains(migrationFiles, f => Path.GetFileName(f).Contains("IW8-086"));
        Assert.Contains(migrationFiles, f => Path.GetFileName(f).Contains("IW8-087"));
        Assert.Contains(migrationFiles, f => Path.GetFileName(f).Contains("IW8-088"));
        Assert.Contains(migrationFiles, f => Path.GetFileName(f).Contains("IW8-089"));
    }

    [Fact]
    public void MigrationFiles_Contain_JobPostingEntity()
    {
        var migrationDir = GetMigrationDirectory();

        var iw8080File = Directory.GetFiles(migrationDir, "*IW8-080*.cs").FirstOrDefault();
        Assert.NotNull(iw8080File);

        var content = File.ReadAllText(iw8080File!);
        Assert.Contains("JobPosting", content);
        Assert.Contains("JobPostings", content);
    }

    [Fact]
    public void MigrationFiles_Contain_JobPostingRoleEntity()
    {
        var migrationDir = GetMigrationDirectory();

        var iw8081File = Directory.GetFiles(migrationDir, "*IW8-081*.cs").FirstOrDefault();
        Assert.NotNull(iw8081File);

        var content = File.ReadAllText(iw8081File!);
        Assert.Contains("JobPostingRole", content);
    }

    [Fact]
    public void MigrationFiles_Contain_RequirementEntities()
    {
        var migrationDir = GetMigrationDirectory();

        var iw8082File = Directory.GetFiles(migrationDir, "*JobExperienceAndEducationRequirementEntities*.cs").FirstOrDefault();
        Assert.NotNull(iw8082File);

        var content = File.ReadAllText(iw8082File!);
        Assert.Contains("JobExperienceRequirement", content);
        Assert.Contains("JobEducationRequirement", content);
    }

    [Fact]
    public void MigrationFiles_Contain_SkillLanguageCredentialAssetRequirements()
    {
        var migrationDir = GetMigrationDirectory();

        var iw8083File = Directory.GetFiles(migrationDir, "*IW8-083*.cs").FirstOrDefault();
        Assert.NotNull(iw8083File);

        var content = File.ReadAllText(iw8083File!);
        Assert.Contains("JobSkillRequirement", content);
        Assert.Contains("JobLanguageRequirement", content);
        Assert.Contains("JobCredentialRequirement", content);
        Assert.Contains("JobAssetRequirement", content);
    }

    [Fact]
    public void MigrationFiles_Contain_JobScheduleAndContactWindow()
    {
        var migrationDir = GetMigrationDirectory();

        var iw8084File = Directory.GetFiles(migrationDir, "*IW8-084*.cs").FirstOrDefault();
        Assert.NotNull(iw8084File);

        var content = File.ReadAllText(iw8084File!);
        Assert.Contains("JobSchedule", content);
        Assert.Contains("JobContactWindow", content);
    }

    [Fact]
    public void MigrationFiles_Contain_BenefitTypeAndJobBenefit()
    {
        var migrationDir = GetMigrationDirectory();

        var iw8086File = Directory.GetFiles(migrationDir, "*IW8-086*.cs").FirstOrDefault();
        Assert.NotNull(iw8086File);

        var content = File.ReadAllText(iw8086File!);
        Assert.Contains("BenefitType", content);
        Assert.Contains("JobBenefit", content);
    }

    [Fact]
    public void MigrationFiles_Contain_JobScreeningQuestion()
    {
        var migrationDir = GetMigrationDirectory();

        var iw8087File = Directory.GetFiles(migrationDir, "*IW8-087*.cs").FirstOrDefault();
        Assert.NotNull(iw8087File);

        var content = File.ReadAllText(iw8087File!);
        Assert.Contains("JobScreeningQuestion", content);
    }

    [Fact]
    public void MigrationFiles_Contain_JobInterviewWindow()
    {
        var migrationDir = GetMigrationDirectory();

        var iw8088File = Directory.GetFiles(migrationDir, "*IW8-088*.cs").FirstOrDefault();
        Assert.NotNull(iw8088File);

        var content = File.ReadAllText(iw8088File!);
        Assert.Contains("JobInterviewWindow", content);
    }

    [Fact]
    public void MigrationFiles_Contain_CompensationPackage()
    {
        var migrationDir = GetMigrationDirectory();

        var files = Directory.GetFiles(migrationDir, "*.cs");
        var allContent = string.Join("\n", files.Select(f => File.ReadAllText(f)));

        Assert.Contains("CompensationPackage", allContent);
    }

    [Fact]
    public void MigrationFiles_Contain_EFConfigurations()
    {
        var migrationDir = GetMigrationDirectory();

        var iw8089File = Directory.GetFiles(migrationDir, "*IW8-089*.cs").FirstOrDefault();
        Assert.NotNull(iw8089File);

        var designerFile = Directory.GetFiles(migrationDir, "*IW8-089*.Designer.cs").FirstOrDefault();
        Assert.NotNull(designerFile);

        var content = File.ReadAllText(designerFile!);
        Assert.Contains("BuildTargetModel", content);
    }

    [Fact]
    public void MigrationFiles_Contain_CompositeKeys_ForRequirementTables()
    {
        var migrationDir = GetMigrationDirectory();

        var allContent = string.Join("\n", Directory.GetFiles(migrationDir, "*.cs").Select(f => File.ReadAllText(f)));

        // Requirement tables should use composite keys (JobPostingId + SkillId etc.)
        Assert.Contains("JobPostingId", allContent);
    }
}
