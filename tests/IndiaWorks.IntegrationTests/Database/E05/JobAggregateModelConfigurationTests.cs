using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E05;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E05;

public sealed class JobAggregateModelConfigurationTests
{
    private readonly AppDbContext _context;

    public JobAggregateModelConfigurationTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=Test_Metadata_Only;TrustServerCertificate=True;")
            .Options;

        _context = new AppDbContext(options);
    }

    // --- JobPosting aggregate root ---

    [Fact]
    public void JobPosting_ModelConfiguration_HasAggregateOwnership()
    {
        var entityType = _context.Model.FindEntityType(typeof(JobPosting));
        Assert.NotNull(entityType);

        Assert.Equal("JobPostings", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(JobPosting.Id), primaryKey.Properties.Single().Name);

        var orgId = entityType.FindProperty(nameof(JobPosting.OrganisationId));
        Assert.NotNull(orgId);
        Assert.False(orgId.IsNullable);

        var title = entityType.FindProperty(nameof(JobPosting.Title));
        Assert.NotNull(title);
        Assert.False(title.IsNullable);
        Assert.Equal(250, title.GetMaxLength());

        var description = entityType.FindProperty(nameof(JobPosting.Description));
        Assert.NotNull(description);
        Assert.False(description.IsNullable);

        var engagementMode = entityType.FindProperty(nameof(JobPosting.EngagementMode));
        Assert.NotNull(engagementMode);
        Assert.False(engagementMode.IsNullable);
        Assert.Equal(20, engagementMode.GetMaxLength());

        var vacancyCount = entityType.FindProperty(nameof(JobPosting.VacancyCount));
        Assert.NotNull(vacancyCount);
        Assert.True(vacancyCount.IsNullable);

        var urgency = entityType.FindProperty(nameof(JobPosting.Urgency));
        Assert.NotNull(urgency);
        Assert.False(urgency.IsNullable);
        Assert.Equal(10, urgency.GetMaxLength());

        var status = entityType.FindProperty(nameof(JobPosting.Status));
        Assert.NotNull(status);
        Assert.False(status.IsNullable);
        Assert.Equal(20, status.GetMaxLength());

        var createdAt = entityType.FindProperty(nameof(JobPosting.CreatedAt));
        Assert.NotNull(createdAt);
        Assert.False(createdAt.IsNullable);
        Assert.Equal(3, createdAt.GetPrecision());

        var updatedAt = entityType.FindProperty(nameof(JobPosting.UpdatedAt));
        Assert.NotNull(updatedAt);
        Assert.True(updatedAt.IsNullable);
        Assert.Equal(3, updatedAt.GetPrecision());
    }

    [Fact]
    public void JobPosting_ModelConfiguration_HasCorrectForeignKeysAndDeleteBehaviors()
    {
        var entityType = _context.Model.FindEntityType(typeof(JobPosting));
        Assert.NotNull(entityType);

        var orgFk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(Organisation));
        Assert.NotNull(orgFk);
        Assert.Equal(DeleteBehavior.Restrict, orgFk.DeleteBehavior);
    }

    [Fact]
    public void JobPosting_ModelConfiguration_HasRequiredIndexes()
    {
        var entityType = _context.Model.FindEntityType(typeof(JobPosting));
        Assert.NotNull(entityType);

        var indexes = entityType.GetIndexes().ToList();
        Assert.Contains(indexes, i => i.Properties.Any(p => p.Name == nameof(JobPosting.OrganisationId)));
        Assert.Contains(indexes, i => i.Properties.Any(p => p.Name == nameof(JobPosting.Status)));
        Assert.Contains(indexes, i => i.Properties.Any(p => p.Name == nameof(JobPosting.Urgency)));
    }

    // --- JobPostingRole ---

    [Fact]
    public void JobPostingRole_ModelConfiguration_HasCompositeKeyAndRestrictFks()
    {
        var entityType = _context.Model.FindEntityType(typeof(JobPostingRole));
        Assert.NotNull(entityType);

        Assert.Equal("JobPostingRole", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(2, primaryKey.Properties.Count);
        var pkNames = primaryKey.Properties.Select(p => p.Name).ToList();
        Assert.Contains(nameof(JobPostingRole.JobPostingId), pkNames);
        Assert.Contains(nameof(JobPostingRole.RoleId), pkNames);

        var roleFk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(Role));
        Assert.NotNull(roleFk);
        Assert.Equal(DeleteBehavior.Restrict, roleFk.DeleteBehavior);

        var specFk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(Specialisation));
        Assert.NotNull(specFk);
        Assert.Equal(DeleteBehavior.Restrict, specFk.DeleteBehavior);

        var wcFk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(WorkContext));
        Assert.NotNull(wcFk);
        Assert.Equal(DeleteBehavior.Restrict, wcFk.DeleteBehavior);
    }

    // --- JobExperienceRequirement ---

    [Fact]
    public void JobExperienceRequirement_ModelConfiguration_HasKeyAsFkWithCascade()
    {
        var entityType = _context.Model.FindEntityType(typeof(JobExperienceRequirement));
        Assert.NotNull(entityType);

        Assert.Equal("JobExperienceRequirements", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(JobExperienceRequirement.JobPostingId), primaryKey.Properties.Single().Name);

        var policy = entityType.FindProperty(nameof(JobExperienceRequirement.Policy));
        Assert.NotNull(policy);
        Assert.False(policy.IsNullable);
        Assert.Equal(30, policy.GetMaxLength());

        var level = entityType.FindProperty(nameof(JobExperienceRequirement.Level));
        Assert.NotNull(level);
        Assert.False(level.IsNullable);
        Assert.Equal(20, level.GetMaxLength());

        var applicationGate = entityType.FindProperty(nameof(JobExperienceRequirement.ApplicationGate));
        Assert.NotNull(applicationGate);
        Assert.False(applicationGate.IsNullable);
        Assert.Equal(20, applicationGate.GetMaxLength());

        var fk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(JobPosting));
        Assert.NotNull(fk);
        Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior);
    }

    // --- JobEducationRequirement ---

    [Fact]
    public void JobEducationRequirement_ModelConfiguration_HasKeyAndCascadeFk()
    {
        var entityType = _context.Model.FindEntityType(typeof(JobEducationRequirement));
        Assert.NotNull(entityType);

        Assert.Equal("JobEducationRequirements", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(JobEducationRequirement.Id), primaryKey.Properties.Single().Name);

        var educationLevelCode = entityType.FindProperty(nameof(JobEducationRequirement.EducationLevelCode));
        Assert.NotNull(educationLevelCode);
        Assert.False(educationLevelCode.IsNullable);
        Assert.Equal(30, educationLevelCode.GetMaxLength());

        var fk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(JobPosting));
        Assert.NotNull(fk);
        Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior);
    }

    // --- JobSkillRequirement ---

    [Fact]
    public void JobSkillRequirement_ModelConfiguration_HasKeyAndCascadeRestrictFks()
    {
        var entityType = _context.Model.FindEntityType(typeof(JobSkillRequirement));
        Assert.NotNull(entityType);

        Assert.Equal("JobSkillRequirements", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(JobSkillRequirement.Id), primaryKey.Properties.Single().Name);

        var level = entityType.FindProperty(nameof(JobSkillRequirement.Level));
        Assert.NotNull(level);
        Assert.False(level.IsNullable);
        Assert.Equal(20, level.GetMaxLength());

        var fk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(JobPosting));
        Assert.NotNull(fk);
        Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior);

        var skillFk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(Skill));
        Assert.NotNull(skillFk);
        Assert.Equal(DeleteBehavior.Restrict, skillFk.DeleteBehavior);
    }

    // --- JobLanguageRequirement ---

    [Fact]
    public void JobLanguageRequirement_ModelConfiguration_HasKeyAndCascadeFk()
    {
        var entityType = _context.Model.FindEntityType(typeof(JobLanguageRequirement));
        Assert.NotNull(entityType);

        Assert.Equal("JobLanguageRequirements", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(JobLanguageRequirement.Id), primaryKey.Properties.Single().Name);

        var languageCode = entityType.FindProperty(nameof(JobLanguageRequirement.LanguageCode));
        Assert.NotNull(languageCode);
        Assert.False(languageCode.IsNullable);
        Assert.Equal(10, languageCode.GetMaxLength());

        var fk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(JobPosting));
        Assert.NotNull(fk);
        Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior);
    }

    // --- JobCredentialRequirement ---

    [Fact]
    public void JobCredentialRequirement_ModelConfiguration_HasKeyAndCascadeRestrictFks()
    {
        var entityType = _context.Model.FindEntityType(typeof(JobCredentialRequirement));
        Assert.NotNull(entityType);

        Assert.Equal("JobCredentialRequirements", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(JobCredentialRequirement.Id), primaryKey.Properties.Single().Name);

        var level = entityType.FindProperty(nameof(JobCredentialRequirement.Level));
        Assert.NotNull(level);
        Assert.False(level.IsNullable);
        Assert.Equal(20, level.GetMaxLength());

        var fk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(JobPosting));
        Assert.NotNull(fk);
        Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior);

        var credFk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(CredentialType));
        Assert.NotNull(credFk);
        Assert.Equal(DeleteBehavior.Restrict, credFk.DeleteBehavior);
    }

    // --- JobAssetRequirement ---

    [Fact]
    public void JobAssetRequirement_ModelConfiguration_HasKeyAndCascadeRestrictFks()
    {
        var entityType = _context.Model.FindEntityType(typeof(JobAssetRequirement));
        Assert.NotNull(entityType);

        Assert.Equal("JobAssetRequirements", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(JobAssetRequirement.Id), primaryKey.Properties.Single().Name);

        var level = entityType.FindProperty(nameof(JobAssetRequirement.Level));
        Assert.NotNull(level);
        Assert.False(level.IsNullable);
        Assert.Equal(20, level.GetMaxLength());

        var fk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(JobPosting));
        Assert.NotNull(fk);
        Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior);

        var assetFk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(AssetType));
        Assert.NotNull(assetFk);
        Assert.Equal(DeleteBehavior.Restrict, assetFk.DeleteBehavior);
    }

    // --- JobSchedule ---

    [Fact]
    public void JobSchedule_ModelConfiguration_HasKeyAndCascadeFk()
    {
        var entityType = _context.Model.FindEntityType(typeof(JobSchedule));
        Assert.NotNull(entityType);

        Assert.Equal("JobSchedules", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(JobSchedule.Id), primaryKey.Properties.Single().Name);

        var monday = entityType.FindProperty(nameof(JobSchedule.Monday));
        Assert.NotNull(monday);
        Assert.False(monday.IsNullable);

        var isNightShift = entityType.FindProperty(nameof(JobSchedule.IsNightShift));
        Assert.NotNull(isNightShift);
        Assert.False(isNightShift.IsNullable);

        var isRotational = entityType.FindProperty(nameof(JobSchedule.IsRotational));
        Assert.NotNull(isRotational);
        Assert.False(isRotational.IsNullable);

        var fk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(JobPosting));
        Assert.NotNull(fk);
        Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior);
    }

    // --- JobContactWindow ---

    [Fact]
    public void JobContactWindow_ModelConfiguration_HasKeyAndCascadeFk()
    {
        var entityType = _context.Model.FindEntityType(typeof(JobContactWindow));
        Assert.NotNull(entityType);

        Assert.Equal("JobContactWindows", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(JobContactWindow.Id), primaryKey.Properties.Single().Name);

        var isCallAllowed = entityType.FindProperty(nameof(JobContactWindow.IsCallAllowed));
        Assert.NotNull(isCallAllowed);
        Assert.False(isCallAllowed.IsNullable);

        var isWhatsappAllowed = entityType.FindProperty(nameof(JobContactWindow.IsWhatsappAllowed));
        Assert.NotNull(isWhatsappAllowed);
        Assert.False(isWhatsappAllowed.IsNullable);

        var isSmsAllowed = entityType.FindProperty(nameof(JobContactWindow.IsSmsAllowed));
        Assert.NotNull(isSmsAllowed);
        Assert.False(isSmsAllowed.IsNullable);

        var fk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(JobPosting));
        Assert.NotNull(fk);
        Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior);
    }

    // --- CompensationPackage ---

    [Fact]
    public void CompensationPackage_ModelConfiguration_HasMoneyPrecisionAndUniqueConstraint()
    {
        var entityType = _context.Model.FindEntityType(typeof(CompensationPackage));
        Assert.NotNull(entityType);

        Assert.Equal("CompensationPackages", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(CompensationPackage.Id), primaryKey.Properties.Single().Name);

        var fixedGrossAmount = entityType.FindProperty(nameof(CompensationPackage.FixedGrossAmount));
        Assert.NotNull(fixedGrossAmount);
        Assert.True(fixedGrossAmount.IsNullable);
        Assert.Equal(18, fixedGrossAmount.GetPrecision());
        Assert.Equal(2, fixedGrossAmount.GetScale());

        var grossMinAmount = entityType.FindProperty(nameof(CompensationPackage.GrossMinAmount));
        Assert.NotNull(grossMinAmount);
        Assert.True(grossMinAmount.IsNullable);
        Assert.Equal(18, grossMinAmount.GetPrecision());
        Assert.Equal(2, grossMinAmount.GetScale());

        var grossMaxAmount = entityType.FindProperty(nameof(CompensationPackage.GrossMaxAmount));
        Assert.NotNull(grossMaxAmount);
        Assert.True(grossMaxAmount.IsNullable);
        Assert.Equal(18, grossMaxAmount.GetPrecision());
        Assert.Equal(2, grossMaxAmount.GetScale());

        var inHandAmount = entityType.FindProperty(nameof(CompensationPackage.InHandAmount));
        Assert.NotNull(inHandAmount);
        Assert.True(inHandAmount.IsNullable);
        Assert.Equal(18, inHandAmount.GetPrecision());
        Assert.Equal(2, inHandAmount.GetScale());

        var fk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(JobPosting));
        Assert.NotNull(fk);
        Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior);

        var uniqueIndex = entityType.GetIndexes()
            .FirstOrDefault(i => i.IsUnique && i.Properties.Any(p => p.Name == nameof(CompensationPackage.JobPostingId)));
        Assert.NotNull(uniqueIndex);
    }

    // --- BonusComponent ---

    [Fact]
    public void BonusComponent_ModelConfiguration_HasMoneyPrecisionAndCascadeFk()
    {
        var entityType = _context.Model.FindEntityType(typeof(BonusComponent));
        Assert.NotNull(entityType);

        Assert.Equal("BonusComponents", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(BonusComponent.Id), primaryKey.Properties.Single().Name);

        var amount = entityType.FindProperty(nameof(BonusComponent.Amount));
        Assert.NotNull(amount);
        Assert.True(amount.IsNullable);
        Assert.Equal(18, amount.GetPrecision());
        Assert.Equal(2, amount.GetScale());

        var percentOfGross = entityType.FindProperty(nameof(BonusComponent.PercentOfGross));
        Assert.NotNull(percentOfGross);
        Assert.True(percentOfGross.IsNullable);
        Assert.Equal(5, percentOfGross.GetPrecision());
        Assert.Equal(2, percentOfGross.GetScale());

        var fk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(CompensationPackage));
        Assert.NotNull(fk);
        Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior);
    }

    // --- JobBenefit ---

    [Fact]
    public void JobBenefit_ModelConfiguration_HasCascadeAndRestrictFks()
    {
        var entityType = _context.Model.FindEntityType(typeof(JobBenefit));
        Assert.NotNull(entityType);

        Assert.Equal("JobBenefits", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(JobBenefit.Id), primaryKey.Properties.Single().Name);

        var fk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(JobPosting));
        Assert.NotNull(fk);
        Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior);

        var benefitFk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(BenefitType));
        Assert.NotNull(benefitFk);
        Assert.Equal(DeleteBehavior.Restrict, benefitFk.DeleteBehavior);
    }

    // --- JobInterviewWindow ---

    [Fact]
    public void JobInterviewWindow_ModelConfiguration_HasCascadeAndRestrictFks()
    {
        var entityType = _context.Model.FindEntityType(typeof(JobInterviewWindow));
        Assert.NotNull(entityType);

        Assert.Equal("JobInterviewWindows", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(JobInterviewWindow.Id), primaryKey.Properties.Single().Name);

        var addressVisibility = entityType.FindProperty(nameof(JobInterviewWindow.AddressVisibility));
        Assert.NotNull(addressVisibility);
        Assert.False(addressVisibility.IsNullable);

        var fk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(JobPosting));
        Assert.NotNull(fk);
        Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior);

        var geoFk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(Geography));
        Assert.NotNull(geoFk);
        Assert.Equal(DeleteBehavior.Restrict, geoFk.DeleteBehavior);
    }

    // --- JobScreeningQuestion ---

    [Fact]
    public void JobScreeningQuestion_ModelConfiguration_HasCascadeFkAndIndexes()
    {
        var entityType = _context.Model.FindEntityType(typeof(JobScreeningQuestion));
        Assert.NotNull(entityType);

        Assert.Equal("JobScreeningQuestions", entityType.GetTableName());

        var primaryKey = entityType.FindPrimaryKey();
        Assert.NotNull(primaryKey);
        Assert.Equal(nameof(JobScreeningQuestion.Id), primaryKey.Properties.Single().Name);

        var questionText = entityType.FindProperty(nameof(JobScreeningQuestion.QuestionText));
        Assert.NotNull(questionText);
        Assert.False(questionText.IsNullable);
        Assert.Equal(2000, questionText.GetMaxLength());

        var options = entityType.FindProperty(nameof(JobScreeningQuestion.Options));
        Assert.NotNull(options);
        Assert.True(options.IsNullable);
        Assert.Equal(4000, options.GetMaxLength());

        var displayOrder = entityType.FindProperty(nameof(JobScreeningQuestion.DisplayOrder));
        Assert.NotNull(displayOrder);
        Assert.False(displayOrder.IsNullable);

        var fk = entityType.GetForeignKeys()
            .FirstOrDefault(fk => fk.PrincipalEntityType.ClrType == typeof(JobPosting));
        Assert.NotNull(fk);
        Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior);

        var indexes = entityType.GetIndexes().ToList();
        Assert.Contains(indexes, i => i.Properties.Any(p => p.Name == nameof(JobScreeningQuestion.DisplayOrder)));
    }

    // --- DbSet registrations ---

    [Fact]
    public void All_JobAggregate_DbSets_AreRegisteredInAppDbContext()
    {
        AssertDbSet<JobPosting>();
        AssertDbSet<JobPostingRole>();
        AssertDbSet<JobLocation>();
        AssertDbSet<JobExperienceRequirement>();
        AssertDbSet<JobEducationRequirement>();
        AssertDbSet<JobSkillRequirement>();
        AssertDbSet<JobLanguageRequirement>();
        AssertDbSet<JobCredentialRequirement>();
        AssertDbSet<JobAssetRequirement>();
        AssertDbSet<JobSchedule>();
        AssertDbSet<JobContactWindow>();
        AssertDbSet<CompensationPackage>();
        AssertDbSet<BonusComponent>();
        AssertDbSet<BenefitType>();
        AssertDbSet<JobBenefit>();
        AssertDbSet<JobInterviewWindow>();
        AssertDbSet<JobScreeningQuestion>();
    }

    [Fact]
    public void JobExperienceRequirement_ModelConfiguration_HasCorrectTableAndIndex()
    {
        var entityType = _context.Model.FindEntityType(typeof(JobExperienceRequirement));
        Assert.NotNull(entityType);

        var indexes = entityType.GetIndexes().ToList();
        Assert.Contains(indexes, i => i.Properties.Any(p => p.Name == nameof(JobExperienceRequirement.JobPostingId)));
    }

    private void AssertDbSet<T>() where T : class
        {
            var typeMap = new Dictionary<Type, string>
            {
                { typeof(JobPosting), "JobPostings" },
                { typeof(JobPostingRole), "JobPostingRoles" },
                { typeof(JobLocation), "JobLocations" },
                { typeof(JobExperienceRequirement), "JobExperienceRequirements" },
                { typeof(JobEducationRequirement), "JobEducationRequirements" },
                { typeof(JobSkillRequirement), "JobSkillRequirements" },
                { typeof(JobLanguageRequirement), "JobLanguageRequirements" },
                { typeof(JobCredentialRequirement), "JobCredentialRequirements" },
                { typeof(JobAssetRequirement), "JobAssetRequirements" },
                { typeof(JobSchedule), "JobSchedules" },
                { typeof(JobContactWindow), "JobContactWindows" },
                { typeof(CompensationPackage), "CompensationPackages" },
                { typeof(BonusComponent), "BonusComponents" },
                { typeof(BenefitType), "BenefitTypes" },
                { typeof(JobBenefit), "JobBenefits" },
                { typeof(JobInterviewWindow), "JobInterviewWindows" },
                { typeof(JobScreeningQuestion), "JobScreeningQuestions" },
            };
            string propertyName = typeMap.TryGetValue(typeof(T), out var name) ? name : typeof(T).Name;
            var dbSetProperty = typeof(AppDbContext).GetProperty(propertyName);
            Assert.NotNull(dbSetProperty);
            Assert.Equal(typeof(DbSet<T>), dbSetProperty.PropertyType);
        }
}
