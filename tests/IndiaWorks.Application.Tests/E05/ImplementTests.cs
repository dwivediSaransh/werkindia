using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E13.Add;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E13;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E05;

public class ImplementTests
{
    private readonly RoleTemplateDefaultRequirementService _service;

    public ImplementTests()
    {
        _service = new RoleTemplateDefaultRequirementService(
            NullLogger<RoleTemplateDefaultRequirementService>.Instance);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsDefaults_ForRoleOnly()
    {
        // Arrange
        var request = new RoleTemplateDefaultRequirementRequest(RoleId: 1);

        // Act
        var result = await _service.ExecuteAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.RoleId);
        Assert.Null(result.SpecialisationId);
        Assert.Null(result.WorkContextId);
        Assert.NotNull(result.DefaultRequirements);
        Assert.Equal(3, result.DefaultRequirements.Count); // Skill, Language, Experience

        var skillReq = Assert.Single(result.DefaultRequirements, 
            r => r.RequirementType == "Skill" && r.Value == "Role-1-core");
        Assert.Equal(RequirementLevel.Required, skillReq.Level);
        Assert.Equal(ApplicationGate.None, skillReq.Gate);

        var langReq = Assert.Single(result.DefaultRequirements, 
            r => r.RequirementType == "Language" && r.Value == "EN");
        Assert.Equal(RequirementLevel.Required, langReq.Level);
        Assert.Equal(ApplicationGate.Warn, langReq.Gate);

        var expReq = Assert.Single(result.DefaultRequirements, 
            r => r.RequirementType == "Experience" && r.Value == "Role-1-minimum");
        Assert.Equal(RequirementLevel.Required, expReq.Level);
        Assert.Equal(ApplicationGate.Block, expReq.Gate);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsDefaults_WithSpecialisation()
    {
        // Arrange
        var request = new RoleTemplateDefaultRequirementRequest(
            RoleId: 2,
            SpecialisationId: 10);

        // Act
        var result = await _service.ExecuteAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.RoleId);
        Assert.Equal(10, result.SpecialisationId);
        Assert.Null(result.WorkContextId);
        Assert.NotNull(result.DefaultRequirements);
        Assert.Equal(4, result.DefaultRequirements.Count); // Skill (base), Specialisation Skill, Language, Experience

        var baseSkill = Assert.Single(result.DefaultRequirements, 
            r => r.RequirementType == "Skill" && r.Value == "Role-2-core");
        Assert.Equal(RequirementLevel.Required, baseSkill.Level);

        var specSkill = Assert.Single(result.DefaultRequirements, 
            r => r.RequirementType == "Skill" && r.Value == "Specialisation-10-specific");
        Assert.Equal(RequirementLevel.Preferred, specSkill.Level);
        Assert.Equal(ApplicationGate.Warn, specSkill.Gate);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsDefaults_WithWorkContext()
    {
        // Arrange
        var request = new RoleTemplateDefaultRequirementRequest(
            RoleId: 3,
            WorkContextId: 20);

        // Act
        var result = await _service.ExecuteAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.RoleId);
        Assert.Null(result.SpecialisationId);
        Assert.Equal(20, result.WorkContextId);
        Assert.NotNull(result.DefaultRequirements);
        Assert.Equal(4, result.DefaultRequirements.Count); // Skill, Language, Experience, WorkContext Skill

        var workContextSkill = Assert.Single(result.DefaultRequirements, 
            r => r.RequirementType == "Skill" && r.Value == "WorkContext-20-context");
        Assert.Equal(RequirementLevel.Required, workContextSkill.Level);
        Assert.Equal(ApplicationGate.Block, workContextSkill.Gate);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsValidationFailed_ForInvalidRoleId()
    {
        // Arrange
        var request = new RoleTemplateDefaultRequirementRequest(RoleId: 0);

        // Act
        var result = await _service.ExecuteAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(0, result.RoleId);
        Assert.Equal(RoleTemplateDefaultRequirementErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Contains("RoleId must be a positive integer", result.ErrorMessage);
    }

    [Fact]
    public async Task ExecuteAsync_ValidationDoesNotExposeSensitiveValues()
    {
        // Arrange
        var requestInvalidRole = new RoleTemplateDefaultRequirementRequest(RoleId: 0);

        // Act
        var result = await _service.ExecuteAsync(requestInvalidRole);

        // Debug: Print the actual error message
        System.Console.WriteLine($"Debug: ErrorMessage = '{result.ErrorMessage}'");
        System.Console.WriteLine($"Debug: ErrorMessage length = {result.ErrorMessage?.Length ?? 0}");
        if (result.ErrorMessage != null)
        {
            for (int i = 0; i < result.ErrorMessage.Length; i++)
            {
                System.Console.WriteLine($"Debug: [{i:2}] '{result.ErrorMessage[i]}' ({(int)result.ErrorMessage[i]})");
            }
        }

        // Assert
        Assert.False(result.IsSuccess);
        // Ensure error message doesn't contain PII-like patterns
        Assert.DoesNotContain("@", result.ErrorMessage ?? string.Empty);
        Assert.DoesNotContain("token", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ssn", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("aadhaar", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("pan", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("email", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("phone", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        // Allow common words and punctuation in validation messages
        Assert.Contains("RoleId must be a positive integer", result.ErrorMessage);
    }
}

public class ValidateJobPublicationServiceTests
{
    private readonly InMemoryOrganisationRepository _orgRepo = new();
    private readonly InMemoryOrganisationMembershipRepository _membershipRepo = new();
    private readonly InMemoryJobPostingRepository _jobPostingRepo = new();
    private readonly InMemoryJobPostingRoleRepository _jobPostingRoleRepo = new();
    private readonly InMemoryTaxonomyLookupRepository _taxonomyRepo = new();
    private readonly InMemoryJobLocationRepository _locationRepo = new();
    private readonly InMemoryCompensationPackageRepository _compensationRepo = new();
    private readonly InMemoryJobCredentialRequirementRepository _credentialRepo = new();
    private readonly InMemoryJobEducationRequirementRepository _educationRepo = new();
    private readonly InMemoryJobSkillRequirementRepository _skillRepo = new();
    private readonly InMemoryJobLanguageRequirementRepository _languageRepo = new();
    private readonly InMemoryJobExperienceRequirementRepository _experienceRepo = new();
    private readonly ValidateJobPublicationService _service;

    public ValidateJobPublicationServiceTests()
    {
        _taxonomyRepo.AddJobFamily(JobFamily.Create("ENG", "Engineering", 1));
        _taxonomyRepo.AddRole(Role.Create("Software Engineer", "software-engineer", 1, 1, true));
        _taxonomyRepo.AddSpecialisation(Specialisation.Create(0, "Backend", "BACKEND"));
        _taxonomyRepo.AddWorkContext(WorkContext.Create(0, "REMOTE", "Remote"));
        _taxonomyRepo.AddSkill(Skill.Create("C#", "c-sharp", 1));

        _service = new ValidateJobPublicationService(
            _orgRepo, _membershipRepo, _jobPostingRepo, _jobPostingRoleRepo,
            _taxonomyRepo, _locationRepo, _compensationRepo, _credentialRepo,
            _educationRepo, _skillRepo, _languageRepo, _experienceRepo,
            NullLogger<ValidateJobPublicationService>.Instance);
    }

    [Fact]
    public async Task ValidateAsync_HappyPath_ReturnsOk()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp Pvt Ltd", "Test Corp", EmployerSector.Private, "11-50", "Private Limited", "6201");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(organisation.Id, "Senior Software Engineer", "Develop scalable backend systems.", EngagementMode.FullTime, 2, Urgency.High, DateTime.UtcNow.AddDays(30));
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        await _locationRepo.AddAsync(JobLocation.Create(jobPosting.Id, geographyId: null, addressLine1: "123 Main St", isPrimary: true));
        await _locationRepo.SaveChangesAsync();

        var request = new ValidateJobPublicationRequest(jobPosting.Id, organisation.Id, creatorId);
        var result = await _service.ValidateAsync(request);

        Assert.True(result.IsSuccess);
        Assert.True(result.ValidationPassed);
        Assert.Equal(jobPosting.Id, result.JobPostingId);
    }

    [Fact]
    public async Task ValidateAsync_EmptyJobPostingId_ReturnsValidationFailed()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", organisationType: "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var request = new ValidateJobPublicationRequest(Guid.Empty, organisation.Id, creatorId);
        var result = await _service.ValidateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.False(result.ValidationPassed);
        Assert.Equal(ValidateJobPublicationErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task ValidateAsync_NonMember_ReturnsMembershipRequired()
    {
        var creatorId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", organisationType: "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, otherId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(organisation.Id, "Test", "Description", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        var request = new ValidateJobPublicationRequest(jobPosting.Id, organisation.Id, creatorId);
        var result = await _service.ValidateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidateJobPublicationErrorCodes.MembershipRequired, result.ErrorCode);
    }

    [Fact]
    public async Task ValidateAsync_ViewerRole_ReturnsRoleNotAllowed()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", organisationType: "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Viewer);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(organisation.Id, "Test", "Description", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        var request = new ValidateJobPublicationRequest(jobPosting.Id, organisation.Id, creatorId);
        var result = await _service.ValidateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidateJobPublicationErrorCodes.RoleNotAllowed, result.ErrorCode);
    }

    [Fact]
    public async Task ValidateAsync_JobNotFound_ReturnsJobPostingNotFound()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", organisationType: "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var request = new ValidateJobPublicationRequest(Guid.NewGuid(), organisation.Id, creatorId);
        var result = await _service.ValidateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidateJobPublicationErrorCodes.JobPostingNotFound, result.ErrorCode);
    }

    [Fact]
    public async Task ValidateAsync_NoPrimaryLocation_ReturnsPrimaryLocationRequired()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", organisationType: "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(organisation.Id, "Test", "Description", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        await _locationRepo.AddAsync(JobLocation.Create(jobPosting.Id, geographyId: null, addressLine1: "123 Main St", isPrimary: false));
        await _locationRepo.SaveChangesAsync();

        var request = new ValidateJobPublicationRequest(jobPosting.Id, organisation.Id, creatorId);
        var result = await _service.ValidateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidateJobPublicationErrorCodes.PrimaryLocationRequired, result.ErrorCode);
    }

    [Fact]
    public async Task ValidateAsync_ExpiredClosingDate_ReturnsExpiredClosingDate()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", organisationType: "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(organisation.Id, "Test", "Description", EngagementMode.FullTime, expiresAt: DateTime.UtcNow.AddDays(-1));
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        await _locationRepo.AddAsync(JobLocation.Create(jobPosting.Id, geographyId: null, addressLine1: "123 Main St", isPrimary: true));
        await _locationRepo.SaveChangesAsync();

        var request = new ValidateJobPublicationRequest(jobPosting.Id, organisation.Id, creatorId);
        var result = await _service.ValidateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidateJobPublicationErrorCodes.ExpiredClosingDate, result.ErrorCode);
    }

    [Fact]
    public async Task ValidateAsync_NegativeVacancyCount_ReturnsInvalidVacancyCount()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", organisationType: "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(organisation.Id, "Test", "Description", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        // Bypass domain validation to set negative vacancy count for validation-service testing
        var vacancyProp = typeof(JobPosting).GetProperty("VacancyCount", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        vacancyProp.SetValue(jobPosting, -1);
        await _jobPostingRepo.SaveChangesAsync();

        await _locationRepo.AddAsync(JobLocation.Create(jobPosting.Id, geographyId: null, addressLine1: "123 Main St", isPrimary: true));
        await _locationRepo.SaveChangesAsync();

        var request = new ValidateJobPublicationRequest(jobPosting.Id, organisation.Id, creatorId);
        var result = await _service.ValidateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidateJobPublicationErrorCodes.InvalidVacancyCount, result.ErrorCode);
    }

    [Fact]
    public async Task ValidateAsync_InvalidCompensationRange_ReturnsInvalidCompensation()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", organisationType: "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(organisation.Id, "Test", "Description", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        await _locationRepo.AddAsync(JobLocation.Create(jobPosting.Id, geographyId: null, addressLine1: "123 Main St", isPrimary: true));
        await _locationRepo.SaveChangesAsync();

        // Domain validation rejects min > max at creation; use reflection to set invalid range for validation-service testing
        var compensation = CompensationPackage.Create(jobPosting.Id, CurrencyCode.INR, PayFrequency.Monthly, grossMinAmount: 30000, grossMaxAmount: 50000);
        await _compensationRepo.AddAsync(compensation);
        await _compensationRepo.SaveChangesAsync();

        var minProp = typeof(CompensationPackage).GetProperty("GrossMinAmount", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var maxProp = typeof(CompensationPackage).GetProperty("GrossMaxAmount", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        minProp.SetValue(compensation, 50000m);
        maxProp.SetValue(compensation, 30000m);
        await _compensationRepo.SaveChangesAsync();

        var request = new ValidateJobPublicationRequest(jobPosting.Id, organisation.Id, creatorId);
        var result = await _service.ValidateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidateJobPublicationErrorCodes.InvalidCompensation, result.ErrorCode);
    }

    [Fact]
    public async Task ValidateAsync_RequiredSkillNotFoundInTaxonomy_ReturnsRequiredSkillMissing()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", organisationType: "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(organisation.Id, "Test", "Description", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        await _locationRepo.AddAsync(JobLocation.Create(jobPosting.Id, geographyId: null, addressLine1: "123 Main St", isPrimary: true));
        await _locationRepo.SaveChangesAsync();

        // Role-specific requirements only validate when a JobPostingRole exists
        await _jobPostingRoleRepo.AddAsync(JobPostingRole.Create(jobPosting.Id, roleId: 1));
        await _jobPostingRoleRepo.SaveChangesAsync();

        await _skillRepo.AddAsync(JobSkillRequirement.Create(jobPosting.Id, 999, RequirementLevel.Required, ApplicationGate.Block));
        await _skillRepo.SaveChangesAsync();

        var request = new ValidateJobPublicationRequest(jobPosting.Id, organisation.Id, creatorId);
        var result = await _service.ValidateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidateJobPublicationErrorCodes.RequiredSkillMissing, result.ErrorCode);
    }

    [Fact]
    public async Task ValidateAsync_ValidationDoesNotExposeSensitiveValues()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", organisationType: "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(organisation.Id, "Test Title", "Description", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        // Bypass domain validation to set empty title for validation-service testing
        var titleProp = typeof(JobPosting).GetProperty("Title", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        titleProp.SetValue(jobPosting, "");
        await _jobPostingRepo.SaveChangesAsync();

        await _locationRepo.AddAsync(JobLocation.Create(jobPosting.Id, geographyId: null, addressLine1: "123 Main St", isPrimary: true));
        await _locationRepo.SaveChangesAsync();

        var request = new ValidateJobPublicationRequest(jobPosting.Id, organisation.Id, creatorId);
        var result = await _service.ValidateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.DoesNotContain("@", result.ErrorMessage ?? string.Empty);
        Assert.DoesNotContain("token", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("aadhaar", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("pan", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("email", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("phone", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }
}

// In-memory repositories for ValidateJobPublicationService tests

public class InMemoryJobLocationRepository : IJobLocationRepository
{
    private readonly Dictionary<Guid, JobLocation> _locations = new();
    public int SaveChangesCount { get; private set; }

    public Task AddAsync(JobLocation jobLocation, CancellationToken cancellationToken = default)
    {
        _locations[jobLocation.Id] = jobLocation;
        return Task.CompletedTask;
    }

    public Task<JobLocation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _locations.TryGetValue(id, out var location);
        return Task.FromResult(location);
    }

    public Task<IReadOnlyList<JobLocation>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        var list = _locations.Values.Where(l => l.JobPostingId == jobPostingId).ToList();
        return Task.FromResult<IReadOnlyList<JobLocation>>(list);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCount++;
        return Task.CompletedTask;
    }
}

public class InMemoryCompensationPackageRepository : ICompensationPackageRepository
{
    private readonly Dictionary<Guid, CompensationPackage> _compensations = new();
    public int SaveChangesCount { get; private set; }

    public Task AddAsync(CompensationPackage compensation, CancellationToken cancellationToken = default)
    {
        _compensations[compensation.JobPostingId] = compensation;
        return Task.CompletedTask;
    }

    public Task<CompensationPackage?> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        _compensations.TryGetValue(jobPostingId, out var compensation);
        return Task.FromResult(compensation);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCount++;
        return Task.CompletedTask;
    }
}

public class InMemoryJobCredentialRequirementRepository : IJobCredentialRequirementRepository
{
    private readonly List<JobCredentialRequirement> _requirements = new();
    public int SaveChangesCount { get; private set; }

    public Task AddAsync(JobCredentialRequirement requirement, CancellationToken cancellationToken = default)
    {
        _requirements.Add(requirement);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<JobCredentialRequirement>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        var list = _requirements.Where(r => r.JobPostingId == jobPostingId).ToList();
        return Task.FromResult<IReadOnlyList<JobCredentialRequirement>>(list);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCount++;
        return Task.CompletedTask;
    }
}

public class InMemoryJobEducationRequirementRepository : IJobEducationRequirementRepository
{
    private readonly List<JobEducationRequirement> _requirements = new();
    public int SaveChangesCount { get; private set; }

    public Task AddAsync(JobEducationRequirement requirement, CancellationToken cancellationToken = default)
    {
        _requirements.Add(requirement);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<JobEducationRequirement>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        var list = _requirements.Where(r => r.JobPostingId == jobPostingId).ToList();
        return Task.FromResult<IReadOnlyList<JobEducationRequirement>>(list);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCount++;
        return Task.CompletedTask;
    }
}

public class InMemoryJobSkillRequirementRepository : IJobSkillRequirementRepository
{
    private readonly List<JobSkillRequirement> _requirements = new();
    public int SaveChangesCount { get; private set; }

    public Task AddAsync(JobSkillRequirement requirement, CancellationToken cancellationToken = default)
    {
        _requirements.Add(requirement);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<JobSkillRequirement>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        var list = _requirements.Where(r => r.JobPostingId == jobPostingId).ToList();
        return Task.FromResult<IReadOnlyList<JobSkillRequirement>>(list);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCount++;
        return Task.CompletedTask;
    }
}

public class InMemoryJobLanguageRequirementRepository : IJobLanguageRequirementRepository
{
    private readonly List<JobLanguageRequirement> _requirements = new();
    public int SaveChangesCount { get; private set; }

    public Task AddAsync(JobLanguageRequirement requirement, CancellationToken cancellationToken = default)
    {
        _requirements.Add(requirement);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<JobLanguageRequirement>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        var list = _requirements.Where(r => r.JobPostingId == jobPostingId).ToList();
        return Task.FromResult<IReadOnlyList<JobLanguageRequirement>>(list);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCount++;
        return Task.CompletedTask;
    }
}

public class InMemoryJobExperienceRequirementRepository : IJobExperienceRequirementRepository
{
    private readonly List<JobExperienceRequirement> _requirements = new();
    public int SaveChangesCount { get; private set; }

    public Task AddAsync(JobExperienceRequirement requirement, CancellationToken cancellationToken = default)
    {
        _requirements.Add(requirement);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<JobExperienceRequirement>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        var list = _requirements.Where(r => r.JobPostingId == jobPostingId).ToList();
        return Task.FromResult<IReadOnlyList<JobExperienceRequirement>>(list);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCount++;
        return Task.CompletedTask;
    }
}

public class JobLifecycleServiceTests
{
    private readonly InMemoryOrganisationRepository _orgRepo = new();
    private readonly InMemoryOrganisationMembershipRepository _membershipRepo = new();
    private readonly InMemoryJobPostingRepository _jobPostingRepo = new();
    private readonly InMemoryJobPublicationEventRepository _eventRepo = new();
    private readonly InMemoryJobModerationReviewRepository _moderationRepo = new();
    private readonly InMemoryEntitlementEvaluatorRepository _entitlementRepo = new();
    private readonly InMemoryJobLocationRepository _locationRepo = new();
    private readonly InMemoryTaxonomyLookupRepository _taxonomyRepo = new();
    private readonly InMemoryJobPostingRoleRepository _jobPostingRoleRepo = new();
    private readonly InMemoryCompensationPackageRepository _compensationRepo = new();
    private readonly InMemoryJobCredentialRequirementRepository _credentialRepo = new();
    private readonly InMemoryJobEducationRequirementRepository _educationRepo = new();
    private readonly InMemoryJobSkillRequirementRepository _skillRepo = new();
    private readonly InMemoryJobLanguageRequirementRepository _languageRepo = new();
    private readonly InMemoryJobExperienceRequirementRepository _experienceRepo = new();
    private readonly ValidateJobPublicationService _validationService;
    private readonly EntitlementEvaluator _entitlementEvaluator;
    private readonly JobLifecycleService _service;

    public JobLifecycleServiceTests()
    {
        _taxonomyRepo.AddJobFamily(JobFamily.Create("ENG", "Engineering", 1));
        _taxonomyRepo.AddRole(Role.Create("Software Engineer", "software-engineer", 1, 1, true));
        _taxonomyRepo.AddSpecialisation(Specialisation.Create(0, "Backend", "BACKEND"));
        _taxonomyRepo.AddWorkContext(WorkContext.Create(0, "REMOTE", "Remote"));
        _taxonomyRepo.AddSkill(Skill.Create("C#", "c-sharp", 1));

        _validationService = new ValidateJobPublicationService(
            _orgRepo, _membershipRepo, _jobPostingRepo, _jobPostingRoleRepo,
            _taxonomyRepo, _locationRepo, _compensationRepo, _credentialRepo,
            _educationRepo, _skillRepo, _languageRepo, _experienceRepo,
            NullLogger<ValidateJobPublicationService>.Instance);

        _entitlementEvaluator = new EntitlementEvaluator(
            _entitlementRepo,
            NullLogger<EntitlementEvaluator>.Instance);

        _service = new JobLifecycleService(
            _membershipRepo,
            _jobPostingRepo,
            _eventRepo,
            _moderationRepo,
            _validationService,
            _entitlementEvaluator,
            NullLogger<JobLifecycleService>.Instance);
    }

    [Fact]
    public async Task PublishAsync_HappyPath_ReturnsSuccessAndPersistsState()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp Pvt Ltd", "Test Corp", EmployerSector.Private, "11-50", "Private Limited", "6201");
        var orgId = organisation.Id;
        var membership = OrganisationMembership.Create(orgId, userId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(orgId, "Software Engineer", "Develop backend systems.", EngagementMode.FullTime, 2, Urgency.Normal, DateTime.UtcNow.AddDays(30));
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        jobPosting.Submit();
        await _jobPostingRepo.SaveChangesAsync();

        await _locationRepo.AddAsync(JobLocation.Create(jobPosting.Id, geographyId: null, addressLine1: "123 Main St", isPrimary: true));
        await _locationRepo.SaveChangesAsync();

        // Set up entitlement: active subscription + plan entitlement
        var planVersionId = AddSubscription(orgId, SubscriptionStatus.Active);
        AddEntitlement(planVersionId, "JOB_SLOTS", enabled: true, limit: 10m, ResetCadence.Monthly);

        var request = new JobLifecycleRequest(jobPosting.Id, orgId, userId);

        // Act
        var result = await _service.PublishAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(jobPosting.Id, result.JobPostingId);
        Assert.Equal(DraftStatus.Published, result.NewStatus);
        Assert.Equal(JobPublicationEventType.Publish, result.EventType);

        // Verify state persisted
        var updatedPosting = await _jobPostingRepo.GetByIdAsync(jobPosting.Id);
        Assert.Equal(DraftStatus.Published, updatedPosting!.Status);
        Assert.NotNull(updatedPosting.PostedAt);

        // Verify event recorded
        var events = await _eventRepo.GetByJobPostingIdAsync(jobPosting.Id);
        var publishEvent = Assert.Single(events);
        Assert.Equal(JobPublicationEventType.Publish, publishEvent.EventType);
    }

    [Fact]
    public async Task PublishAsync_EmptyJobPostingId_ReturnsValidationFailed()
    {
        var result = await _service.PublishAsync(new JobLifecycleRequest(Guid.Empty, Guid.NewGuid(), Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal(JobLifecycleErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task PublishAsync_NonMember_ReturnsMembershipRequired()
    {
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp Pvt Ltd", "Test Corp", EmployerSector.Private, "11-50", "Private Limited", "6201");
        await _orgRepo.AddAsync(organisation);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(orgId, "Software Engineer", "Develop backend systems.", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        var request = new JobLifecycleRequest(jobPosting.Id, orgId, userId);
        var result = await _service.PublishAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(JobLifecycleErrorCodes.MembershipRequired, result.ErrorCode);
    }

    [Fact]
    public async Task PublishAsync_ViewerRole_ReturnsRoleNotAllowed()
    {
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp Pvt Ltd", "Test Corp", EmployerSector.Private, "11-50", "Private Limited", "6201");
        var membership = OrganisationMembership.Create(orgId, userId, OrganisationRole.Viewer);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(orgId, "Software Engineer", "Develop backend systems.", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        var request = new JobLifecycleRequest(jobPosting.Id, orgId, userId);
        var result = await _service.PublishAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(JobLifecycleErrorCodes.RoleNotAllowed, result.ErrorCode);
    }

    [Fact]
    public async Task PublishAsync_NoActiveSubscription_ReturnsEntitlementDenied()
    {
        var userId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp Pvt Ltd", "Test Corp", EmployerSector.Private, "11-50", "Private Limited", "6201");
        var orgId = organisation.Id;
        var membership = OrganisationMembership.Create(orgId, userId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(orgId, "Software Engineer", "Develop backend systems.", EngagementMode.FullTime, 2, Urgency.Normal, DateTime.UtcNow.AddDays(30));
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        jobPosting.Submit();
        await _jobPostingRepo.SaveChangesAsync();

        await _locationRepo.AddAsync(JobLocation.Create(jobPosting.Id, geographyId: null, addressLine1: "123 Main St", isPrimary: true));
        await _locationRepo.SaveChangesAsync();

        // No subscription set up - entitlement will be denied

        var request = new JobLifecycleRequest(jobPosting.Id, orgId, userId);
        var result = await _service.PublishAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(JobLifecycleErrorCodes.EntitlementDenied, result.ErrorCode);
    }

    [Fact]
    public async Task PublishAsync_ModerationNotApproved_ReturnsModerationNotApproved()
    {
        var userId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp Pvt Ltd", "Test Corp", EmployerSector.Private, "11-50", "Private Limited", "6201");
        var orgId = organisation.Id;
        var membership = OrganisationMembership.Create(orgId, userId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(orgId, "Software Engineer", "Develop backend systems.", EngagementMode.FullTime, 2, Urgency.Normal, DateTime.UtcNow.AddDays(30));
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        jobPosting.Submit();
        await _jobPostingRepo.SaveChangesAsync();

        await _locationRepo.AddAsync(JobLocation.Create(jobPosting.Id, geographyId: null, addressLine1: "123 Main St", isPrimary: true));
        await _locationRepo.SaveChangesAsync();

        // Set up entitlement
        var planVersionId = AddSubscription(orgId, SubscriptionStatus.Active);
        AddEntitlement(planVersionId, "JOB_SLOTS", enabled: true, limit: 10m, ResetCadence.Monthly);

        // Add a rejected moderation review
        var review = JobModerationReview.Create(jobPosting.Id);
        review.Reject("Job description violates guidelines.");
        await _moderationRepo.AddAsync(review);
        await _moderationRepo.SaveChangesAsync();

        var request = new JobLifecycleRequest(jobPosting.Id, orgId, userId);
        var result = await _service.PublishAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(JobLifecycleErrorCodes.ModerationNotApproved, result.ErrorCode);
    }

    [Fact]
    public async Task PauseAsync_HappyPath_ReturnsSuccessAndRecordsEvent()
    {
        // Arrange
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp Pvt Ltd", "Test Corp", EmployerSector.Private, "11-50", "Private Limited", "6201");
        var membership = OrganisationMembership.Create(orgId, userId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(orgId, "Software Engineer", "Develop backend systems.", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        // Publish first
        jobPosting.Submit();
        jobPosting.Publish();
        await _jobPostingRepo.SaveChangesAsync();

        var request = new JobLifecycleRequest(jobPosting.Id, orgId, userId);

        // Act
        var result = await _service.PauseAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(JobPublicationEventType.Pause, result.EventType);

        var events = await _eventRepo.GetByJobPostingIdAsync(jobPosting.Id);
        var pauseEvent = Assert.Single(events);
        Assert.Equal(JobPublicationEventType.Pause, pauseEvent.EventType);
    }

    [Fact]
    public async Task ResumeAsync_HappyPath_ReturnsSuccessAndRecordsEvent()
    {
        // Arrange
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp Pvt Ltd", "Test Corp", EmployerSector.Private, "11-50", "Private Limited", "6201");
        var membership = OrganisationMembership.Create(orgId, userId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(orgId, "Software Engineer", "Develop backend systems.", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        jobPosting.Submit();
        jobPosting.Publish();
        jobPosting.Pause();
        await _jobPostingRepo.SaveChangesAsync();

        var request = new JobLifecycleRequest(jobPosting.Id, orgId, userId);

        // Act
        var result = await _service.ResumeAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(JobPublicationEventType.Resume, result.EventType);

        var events = await _eventRepo.GetByJobPostingIdAsync(jobPosting.Id);
        var resumeEvent = Assert.Single(events);
        Assert.Equal(JobPublicationEventType.Resume, resumeEvent.EventType);
    }

    [Fact]
    public async Task CloseAsync_HappyPath_ReturnsSuccessAndRecordsEvent()
    {
        // Arrange
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp Pvt Ltd", "Test Corp", EmployerSector.Private, "11-50", "Private Limited", "6201");
        var membership = OrganisationMembership.Create(orgId, userId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(orgId, "Software Engineer", "Develop backend systems.", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        jobPosting.Submit();
        jobPosting.Publish();
        await _jobPostingRepo.SaveChangesAsync();

        var request = new JobLifecycleRequest(jobPosting.Id, orgId, userId);

        // Act
        var result = await _service.CloseAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(DraftStatus.Closed, result.NewStatus);
        Assert.Equal(JobPublicationEventType.Close, result.EventType);

        var updatedPosting = await _jobPostingRepo.GetByIdAsync(jobPosting.Id);
        Assert.Equal(DraftStatus.Closed, updatedPosting!.Status);

        var events = await _eventRepo.GetByJobPostingIdAsync(jobPosting.Id);
        var closeEvent = Assert.Single(events);
        Assert.Equal(JobPublicationEventType.Close, closeEvent.EventType);
    }

    [Fact]
    public async Task CloseAsync_AlreadyClosed_ReturnsInvalidStateTransition()
    {
        // Arrange
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp Pvt Ltd", "Test Corp", EmployerSector.Private, "11-50", "Private Limited", "6201");
        var membership = OrganisationMembership.Create(orgId, userId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(orgId, "Software Engineer", "Develop backend systems.", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        jobPosting.Submit();
        jobPosting.Publish();
        jobPosting.Close();
        await _jobPostingRepo.SaveChangesAsync();

        var request = new JobLifecycleRequest(jobPosting.Id, orgId, userId);

        // Act
        var result = await _service.CloseAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(JobLifecycleErrorCodes.InvalidStateTransition, result.ErrorCode);
    }

    [Fact]
    public async Task MarkFilledAsync_HappyPath_ReturnsSuccessAndRecordsEvent()
    {
        // Arrange
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp Pvt Ltd", "Test Corp", EmployerSector.Private, "11-50", "Private Limited", "6201");
        var membership = OrganisationMembership.Create(orgId, userId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(orgId, "Software Engineer", "Develop backend systems.", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        jobPosting.Submit();
        jobPosting.Publish();
        await _jobPostingRepo.SaveChangesAsync();

        var request = new JobLifecycleRequest(jobPosting.Id, orgId, userId);

        // Act
        var result = await _service.MarkFilledAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(JobPublicationEventType.Fill, result.EventType);
        Assert.Equal(DraftStatus.Published, result.NewStatus);

        var events = await _eventRepo.GetByJobPostingIdAsync(jobPosting.Id);
        var fillEvent = Assert.Single(events);
        Assert.Equal(JobPublicationEventType.Fill, fillEvent.EventType);
    }

    [Fact]
    public async Task MarkFilledAsync_NonPublished_ReturnsInvalidStateTransition()
    {
        // Arrange
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp Pvt Ltd", "Test Corp", EmployerSector.Private, "11-50", "Private Limited", "6201");
        var membership = OrganisationMembership.Create(orgId, userId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(orgId, "Software Engineer", "Develop backend systems.", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        // Do not submit/publish — job is still in Draft state

        var request = new JobLifecycleRequest(jobPosting.Id, orgId, userId);

        // Act
        var result = await _service.MarkFilledAsync(request);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(JobLifecycleErrorCodes.InvalidStateTransition, result.ErrorCode);
    }

    [Fact]
    public async Task PublishAsync_ValidationDoesNotExposeSensitiveValues()
    {
        var result = await _service.PublishAsync(new JobLifecycleRequest(Guid.Empty, Guid.Empty, Guid.Empty));

        Assert.False(result.IsSuccess);
        Assert.DoesNotContain("@", result.ErrorMessage ?? string.Empty);
        Assert.DoesNotContain("token", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("aadhaar", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("pan", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("email", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("phone", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    private Guid AddSubscription(
        Guid organisationId,
        SubscriptionStatus status,
        DateTime? periodStart = null,
        DateTime? periodEnd = null)
    {
        var plan = SubscriptionPlan.Create($"PLAN_{Guid.NewGuid():N}", "Test Plan");
        var version = plan.AddVersion(BillingInterval.Monthly, "INR");
        var subscription = OrganisationSubscription.Create(
            organisationId,
            version.Id,
            periodStart ?? DateTime.UtcNow.AddDays(-15),
            periodEnd ?? DateTime.UtcNow.AddDays(15));
        subscription.UpdateStatus(status);
        _entitlementRepo.AddSubscription(subscription);
        return version.Id;
    }

    private void AddEntitlement(
        Guid planVersionId,
        string code,
        bool enabled,
        decimal? limit,
        ResetCadence resetCadence)
    {
        var definition = EntitlementDefinition.Create(
            code,
            code.Replace('_', ' '),
            EntitlementUnit.Count,
            resetCadence);
        var plan = SubscriptionPlan.Create($"PLAN_{Guid.NewGuid():N}", "Test Plan");
        var version = SubscriptionPlanVersion.Create(plan.Id, BillingInterval.Monthly, "INR");
        var entitlement = PlanEntitlement.Create(version, definition, enabled, limit);

        _entitlementRepo.AddEntitlementDefinition(definition);
        _entitlementRepo.AddPlanEntitlement(planVersionId, entitlement);
    }

    private sealed class InMemoryJobPublicationEventRepository : IJobPublicationEventRepository
    {
        private readonly List<JobPublicationEvent> _events = new();

        public Task AddAsync(JobPublicationEvent @event, CancellationToken cancellationToken = default)
        {
            _events.Add(@event);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<JobPublicationEvent>> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
        {
            var list = _events.Where(e => e.JobPostingId == jobPostingId).ToList();
            return Task.FromResult<IReadOnlyList<JobPublicationEvent>>(list);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryJobModerationReviewRepository : IJobModerationReviewRepository
    {
        private readonly List<JobModerationReview> _reviews = new();

        public Task AddAsync(JobModerationReview review, CancellationToken cancellationToken = default)
        {
            _reviews.Add(review);
            return Task.CompletedTask;
        }

        public Task<JobModerationReview?> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_reviews.FirstOrDefault(r => r.JobPostingId == jobPostingId));
        }

        public Task<IReadOnlyList<JobModerationReview>> GetPendingReviewsAsync(int first = 20, string? after = null, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<JobModerationReview>>(_reviews.Where(r => r.Status == ModerationStatus.Pending).ToList());
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryEntitlementEvaluatorRepository : IEntitlementEvaluatorRepository
    {
        private readonly List<EntitlementDefinition> _definitions = new();
        private readonly List<PlanEntitlementRow> _entitlements = new();
        private readonly List<OrganisationSubscription> _subscriptions = new();
        private readonly List<EntitlementUsageEvent> _usageEvents = new();

        public void AddSubscription(OrganisationSubscription subscription) => _subscriptions.Add(subscription);

        public void AddEntitlementDefinition(EntitlementDefinition definition) => _definitions.Add(definition);

        public void AddPlanEntitlement(Guid planVersionId, PlanEntitlement entitlement)
        {
            _entitlements.Add(new PlanEntitlementRow(
                planVersionId,
                entitlement.EntitlementDefinitionCode,
                entitlement.Enabled,
                entitlement.Limit));
        }

        public Task<OrganisationSubscription?> GetActiveSubscriptionAsync(
            Guid organisationId,
            CancellationToken cancellationToken = default)
        {
            var subscription = _subscriptions.FirstOrDefault(s => s.OrganisationId == organisationId);
            return Task.FromResult(subscription);
        }

        public Task<PlanEntitlement?> GetPlanEntitlementAsync(
            Guid planVersionId,
            string entitlementDefinitionCode,
            CancellationToken cancellationToken = default)
        {
            var row = _entitlements.FirstOrDefault(e =>
                e.PlanVersionId == planVersionId &&
                e.EntitlementDefinitionCode == entitlementDefinitionCode);
            if (row is null)
            {
                return Task.FromResult<PlanEntitlement?>(null);
            }

            var definition = EntitlementDefinition.Create(
                row.EntitlementDefinitionCode,
                row.EntitlementDefinitionCode,
                EntitlementUnit.Count,
                ResetCadence.None);
            var version = SubscriptionPlanVersion.Create(Guid.NewGuid(), BillingInterval.Monthly, "INR");
            var entitlement = PlanEntitlement.Create(version, definition, row.Enabled, row.Limit);
            return Task.FromResult<PlanEntitlement?>(entitlement);
        }

        public Task<EntitlementDefinition?> GetEntitlementDefinitionAsync(
            string code,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_definitions.FirstOrDefault(d => d.Code == code));
        }

        public Task<decimal> GetUsageAsync(
            Guid organisationId,
            string entitlementDefinitionCode,
            DateTime windowStart,
            DateTime windowEnd,
            CancellationToken cancellationToken = default)
        {
            var usage = _usageEvents
                .Where(e => e.OrganisationId == organisationId)
                .Where(e => e.EntitlementDefinitionCode == entitlementDefinitionCode)
                .Where(e => e.EventDate >= windowStart && e.EventDate < windowEnd)
                .Sum(e => e.Quantity);

            return Task.FromResult(usage);
        }
    }

    private sealed class PlanEntitlementRow
    {
        public Guid PlanVersionId { get; init; }
        public string EntitlementDefinitionCode { get; init; } = default!;
        public bool Enabled { get; init; }
        public decimal? Limit { get; init; }

        public PlanEntitlementRow(Guid planVersionId, string entitlementDefinitionCode, bool enabled, decimal? limit)
        {
            PlanVersionId = planVersionId;
            EntitlementDefinitionCode = entitlementDefinitionCode;
            Enabled = enabled;
            Limit = limit;
        }
    }
}
