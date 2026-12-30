using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E03.Implement;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E05;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace IndiaWorks.Application.Tests.E05;

public class CreateJobDraftServiceTests
{
    private readonly InMemoryOrganisationRepository _orgRepo = new();
    private readonly InMemoryOrganisationMembershipRepository _membershipRepo = new();
    private readonly InMemoryJobPostingRepository _jobPostingRepo = new();
    private readonly InMemoryJobPostingRoleRepository _jobPostingRoleRepo = new();
    private readonly InMemoryTaxonomyLookupRepository _taxonomyRepo = new();
    private readonly CreateJobDraftService _service;

    public CreateJobDraftServiceTests()
    {
        _taxonomyRepo.AddJobFamily(JobFamily.Create("ENG", "Engineering", 1));
        _taxonomyRepo.AddRole(Role.Create("Software Engineer", "software-engineer", 1, 1, true));
        _taxonomyRepo.AddSpecialisation(Specialisation.Create(0, "Backend", "BACKEND"));
        _taxonomyRepo.AddWorkContext(WorkContext.Create(0, "REMOTE", "Remote"));
        _taxonomyRepo.AddSpecialisation(Specialisation.Create(0, "Frontend", "FRONTEND"));
        _taxonomyRepo.AddWorkContext(WorkContext.Create(0, "HYBRID", "Hybrid"));

        _service = new CreateJobDraftService(
            _orgRepo,
            _membershipRepo,
            _jobPostingRepo,
            _jobPostingRoleRepo,
            _taxonomyRepo,
            new Mock<IJobDraftLocationStore>(MockBehavior.Strict).Object,
            new Mock<IJobDraftRequirementReferences>(MockBehavior.Strict).Object,
            NullLogger<CreateJobDraftService>.Instance);
    }

    [Fact]
    public async Task CreateAsync_HappyPath_CreatesJobDraft()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create(
            legalName: "Test Corp Pvt Ltd",
            tradeName: "Test Corp",
            sector: EmployerSector.Private,
            employeeBand: "11-50",
            organisationType: "Private Limited",
            nic2025Code: "6201");

        var membership = OrganisationMembership.Create(
            organisationId: organisation.Id,
            userAccountId: creatorId,
            role: OrganisationRole.Owner);

        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var request = new CreateJobDraftRequest(
            OrganisationId: organisation.Id,
            CallerUserAccountId: creatorId,
            Title: "Senior Software Engineer",
            Description: "Develop scalable backend systems using .NET and cloud technologies.",
            EngagementMode: EngagementMode.FullTime,
            RoleId: 0,
            VacancyCount: 2,
            Urgency: Urgency.High,
            ExpiresAt: DateTime.UtcNow.AddDays(30));

        var result = await _service.CreateAsync(request);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.JobPostingId);
        Assert.Equal("Senior Software Engineer", result.Title);
        Assert.Equal(DraftStatus.Draft, result.Status);
        Assert.Equal(organisation.Id, result.OrganisationId);

        var jobPosting = await _jobPostingRepo.GetByIdAsync(result.JobPostingId.Value);
        Assert.NotNull(jobPosting);
        Assert.Equal(organisation.Id, jobPosting.OrganisationId);
        Assert.Equal("Senior Software Engineer", jobPosting.Title);

        var jobPostingRole = await _jobPostingRoleRepo.GetByJobPostingIdAsync(result.JobPostingId.Value);
        Assert.NotNull(jobPostingRole);
        Assert.Equal(0, jobPostingRole.RoleId);
    }

    [Fact]
    public async Task CreateAsync_EmptyOrganisationId_ReturnsValidationFailed()
    {
        var creatorId = Guid.NewGuid();
        var request = new CreateJobDraftRequest(
            OrganisationId: Guid.Empty,
            CallerUserAccountId: creatorId,
            Title: "Test",
            Description: "Test",
            EngagementMode: EngagementMode.FullTime,
            RoleId: 0);

        var result = await _service.CreateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(CreateJobDraftErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task CreateAsync_EmptyCallerUserAccountId_ReturnsValidationFailed()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", organisationType: "Private Limited");
        await _orgRepo.AddAsync(organisation);
        await _orgRepo.SaveChangesAsync();

        var request = new CreateJobDraftRequest(
            OrganisationId: organisation.Id,
            CallerUserAccountId: Guid.Empty,
            Title: "Test",
            Description: "Test",
            EngagementMode: EngagementMode.FullTime,
            RoleId: 0);

        var result = await _service.CreateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(CreateJobDraftErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task CreateAsync_EmptyTitle_ReturnsValidationFailed()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", organisationType: "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var request = new CreateJobDraftRequest(
            OrganisationId: organisation.Id,
            CallerUserAccountId: creatorId,
            Title: "",
            Description: "Test",
            EngagementMode: EngagementMode.FullTime,
            RoleId: 0);

        var result = await _service.CreateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(CreateJobDraftErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task CreateAsync_NonMember_ReturnsMembershipRequired()
    {
        var creatorId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", organisationType: "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, otherId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var request = new CreateJobDraftRequest(
            OrganisationId: organisation.Id,
            CallerUserAccountId: creatorId,
            Title: "Test",
            Description: "Test",
            EngagementMode: EngagementMode.FullTime,
            RoleId: 0);

        var result = await _service.CreateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(CreateJobDraftErrorCodes.MembershipRequired, result.ErrorCode);
    }

    [Fact]
    public async Task CreateAsync_ViewerRole_ReturnsRoleNotAllowed()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", organisationType: "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Viewer);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var request = new CreateJobDraftRequest(
            OrganisationId: organisation.Id,
            CallerUserAccountId: creatorId,
            Title: "Test",
            Description: "Test",
            EngagementMode: EngagementMode.FullTime,
            RoleId: 0);

        var result = await _service.CreateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(CreateJobDraftErrorCodes.RoleNotAllowed, result.ErrorCode);
    }

    [Fact]
    public async Task CreateAsync_OrganisationNotFound_ReturnsOrganisationNotFound()
    {
        var creatorId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var membership = OrganisationMembership.Create(orgId, creatorId, OrganisationRole.Owner);
        await _membershipRepo.AddAsync(membership);
        await _membershipRepo.SaveChangesAsync();

        var request = new CreateJobDraftRequest(
            OrganisationId: orgId,
            CallerUserAccountId: creatorId,
            Title: "Test",
            Description: "Test",
            EngagementMode: EngagementMode.FullTime,
            RoleId: 0);

        var result = await _service.CreateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(CreateJobDraftErrorCodes.OrganisationNotFound, result.ErrorCode);
    }

    [Fact]
    public async Task CreateAsync_RoleNotFound_ReturnsRoleNotFound()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", organisationType: "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var request = new CreateJobDraftRequest(
            OrganisationId: organisation.Id,
            CallerUserAccountId: creatorId,
            Title: "Test",
            Description: "Test",
            EngagementMode: EngagementMode.FullTime,
            RoleId: 999);

        var result = await _service.CreateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(CreateJobDraftErrorCodes.RoleNotFound, result.ErrorCode);
    }
}

public class InMemoryOrganisationRepository : IOrganisationRepository
{
    private readonly Dictionary<Guid, Organisation> _organisations = new();
    public int SaveChangesCount { get; private set; }
    public IReadOnlyCollection<Organisation> Organisations => _organisations.Values.ToList();

    public Task AddAsync(Organisation organisation, CancellationToken cancellationToken = default)
    {
        _organisations[organisation.Id] = organisation;
        return Task.CompletedTask;
    }

    public Task<Organisation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _organisations.TryGetValue(id, out var org);
        return Task.FromResult(org);
    }

    public Task<IReadOnlyList<Organisation>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        var organisations = ids.Where(_organisations.ContainsKey).Select(id => _organisations[id]).ToList();
        return Task.FromResult<IReadOnlyList<Organisation>>(organisations);
    }

    public Task<IReadOnlyList<Organisation>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<Organisation>>(_organisations.Values.ToList());
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCount++;
        return Task.CompletedTask;
    }

    public Task<bool> IsUserOrganisationMemberAsync(Guid organisationId, Guid userAccountId, CancellationToken cancellationToken)
    {
        return Task.FromResult(false);
    }
}

public class InMemoryOrganisationMembershipRepository : IOrganisationMembershipRepository
{
    private readonly List<OrganisationMembership> _memberships = new();
    public int SaveChangesCount { get; private set; }
    public IReadOnlyList<OrganisationMembership> Memberships => _memberships;

    public Task AddAsync(OrganisationMembership membership, CancellationToken cancellationToken = default)
    {
        _memberships.Add(membership);
        return Task.CompletedTask;
    }

    public Task<OrganisationMembership?> GetAsync(Guid organisationId, Guid userAccountId, CancellationToken cancellationToken = default)
    {
        var m = _memberships.FirstOrDefault(x => x.OrganisationId == organisationId && x.UserAccountId == userAccountId);
        return Task.FromResult(m);
    }

    public Task<IReadOnlyList<OrganisationMembership>> GetByUserAccountIdAsync(Guid userAccountId, CancellationToken cancellationToken = default)
    {
        var list = _memberships.Where(x => x.UserAccountId == userAccountId).ToList();
        return Task.FromResult<IReadOnlyList<OrganisationMembership>>(list);
    }

    public Task<IReadOnlyList<OrganisationMembership>> GetByOrganisationIdAsync(Guid organisationId, CancellationToken cancellationToken = default)
    {
        var list = _memberships.Where(x => x.OrganisationId == organisationId).ToList();
        return Task.FromResult<IReadOnlyList<OrganisationMembership>>(list);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCount++;
        return Task.CompletedTask;
    }
}

public class InMemoryJobPostingRepository : IJobPostingRepository
{
    private readonly Dictionary<Guid, JobPosting> _jobPostings = new();
    public int SaveChangesCount { get; private set; }
    public IReadOnlyCollection<JobPosting> JobPostings => _jobPostings.Values.ToList();

    public Task AddAsync(JobPosting jobPosting, CancellationToken cancellationToken = default)
    {
        _jobPostings[jobPosting.Id] = jobPosting;
        return Task.CompletedTask;
    }

    public Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _jobPostings.TryGetValue(id, out var jobPosting);
        return Task.FromResult(jobPosting);
    }

    public Task<IReadOnlyList<JobPosting>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        var jobPostings = ids.Where(_jobPostings.ContainsKey).Select(id => _jobPostings[id]).ToList();
        return Task.FromResult<IReadOnlyList<JobPosting>>(jobPostings);
    }

    public Task<IReadOnlyList<JobPosting>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<JobPosting>>(_jobPostings.Values.ToList());
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCount++;
        return Task.CompletedTask;
    }
}

public class InMemoryJobPostingRoleRepository : IJobPostingRoleRepository
{
    private readonly Dictionary<Guid, JobPostingRole> _jobPostingRoles = new();
    public int SaveChangesCount { get; private set; }
    public IReadOnlyCollection<JobPostingRole> JobPostingRoles => _jobPostingRoles.Values.ToList();

    public Task AddAsync(JobPostingRole jobPostingRole, CancellationToken cancellationToken = default)
    {
        _jobPostingRoles[jobPostingRole.JobPostingId] = jobPostingRole;
        return Task.CompletedTask;
    }

    public Task<JobPostingRole?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _jobPostingRoles.TryGetValue(id, out var jobPostingRole);
        return Task.FromResult(jobPostingRole);
    }

    public Task<JobPostingRole?> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_jobPostingRoles.Values.FirstOrDefault(jpr => jpr.JobPostingId == jobPostingId));
    }

    public Task<IReadOnlyList<JobPostingRole>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        var jobPostingRoles = ids.Where(_jobPostingRoles.ContainsKey).Select(id => _jobPostingRoles[id]).ToList();
        return Task.FromResult<IReadOnlyList<JobPostingRole>>(jobPostingRoles);
    }

    public Task<IReadOnlyList<JobPostingRole>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<JobPostingRole>>(_jobPostingRoles.Values.ToList());
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCount++;
        return Task.CompletedTask;
    }
}

public class InMemoryTaxonomyLookupRepository : ITaxonomyLookupRepository
{
    private readonly List<JobFamily> _jobFamilies = new();
    private readonly List<Role> _roles = new();
    private readonly List<Specialisation> _specialisations = new();
    private readonly List<WorkContext> _workContexts = new();
    private readonly List<Skill> _skills = new();
    private readonly List<TaxonomyVersion> _taxonomyVersions = new();
    private readonly List<Geography> _geographies = new();

    public void AddJobFamily(JobFamily jobFamily) => _jobFamilies.Add(jobFamily);
    public void AddRole(Role role) => _roles.Add(role);
    public void AddSpecialisation(Specialisation spec) => _specialisations.Add(spec);
    public void AddWorkContext(WorkContext wc) => _workContexts.Add(wc);
    public void AddSkill(Skill skill) => _skills.Add(skill);
    public void AddTaxonomyVersion(TaxonomyVersion version) => _taxonomyVersions.Add(version);
    public void AddGeography(Geography geography) => _geographies.Add(geography);

    public Task<IReadOnlyList<JobFamily>> GetJobFamiliesAsync(long? taxonomyVersionId = null, string? search = null, bool? isActive = null, CancellationToken cancellationToken = default)
    {
        var query = _jobFamilies.AsQueryable();
        if (taxonomyVersionId.HasValue) query = query.Where(f => f.TaxonomyVersionId == taxonomyVersionId.Value);
        if (isActive.HasValue) query = query.Where(f => f.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(f => f.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || f.Code.Contains(search, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult<IReadOnlyList<JobFamily>>(query.OrderBy(f => f.Name).ToList());
    }

    public Task<IReadOnlyList<Role>> GetRolesAsync(long? jobFamilyId = null, long? taxonomyVersionId = null, string? search = null, bool? isActive = null, CancellationToken cancellationToken = default)
    {
        var query = _roles.AsQueryable();
        if (jobFamilyId.HasValue) query = query.Where(r => r.JobFamilyId == jobFamilyId.Value);
        if (taxonomyVersionId.HasValue) query = query.Where(r => r.TaxonomyVersionId == taxonomyVersionId.Value);
        if (isActive.HasValue) query = query.Where(r => r.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(r => r.CanonicalName.Contains(search, StringComparison.OrdinalIgnoreCase) || r.Slug.Contains(search, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult<IReadOnlyList<Role>>(query.OrderBy(r => r.CanonicalName).ToList());
    }

    public Task<IReadOnlyList<Specialisation>> GetSpecialisationsAsync(long? roleId = null, string? search = null, bool? isActive = null, CancellationToken cancellationToken = default)
    {
        var query = _specialisations.AsQueryable();
        if (roleId.HasValue) query = query.Where(s => s.RoleId == roleId.Value);
        if (isActive.HasValue) query = query.Where(s => s.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(s => s.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || s.Code.Contains(search, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult<IReadOnlyList<Specialisation>>(query.OrderBy(s => s.Name).ToList());
    }

    public Task<IReadOnlyList<WorkContext>> GetWorkContextsAsync(long? roleId = null, string? search = null, bool? isActive = null, CancellationToken cancellationToken = default)
    {
        var query = _workContexts.AsQueryable();
        if (roleId.HasValue) query = query.Where(w => w.RoleId == roleId.Value);
        if (isActive.HasValue) query = query.Where(w => w.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(w => w.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || w.Code.Contains(search, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult<IReadOnlyList<WorkContext>>(query.OrderBy(w => w.Name).ToList());
    }

    public Task<IReadOnlyList<Skill>> GetSkillsAsync(long? taxonomyVersionId = null, string? search = null, bool? isActive = null, CancellationToken cancellationToken = default)
    {
        var query = _skills.AsQueryable();
        if (taxonomyVersionId.HasValue) query = query.Where(s => s.TaxonomyVersionId == taxonomyVersionId.Value);
        if (isActive.HasValue) query = query.Where(s => s.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(s => s.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || s.Code.Contains(search, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult<IReadOnlyList<Skill>>(query.OrderBy(s => s.Name).ToList());
    }

    public Task<IReadOnlyList<TaxonomyVersion>> GetTaxonomyVersionsAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<TaxonomyVersion>>(_taxonomyVersions.OrderBy(v => v.SemanticVersion).ToList());
    }

    public Task<IReadOnlyList<Geography>> GetGeographiesAsync(GeographyType? type = null, string? search = null, bool? hasCoordinates = null, CancellationToken cancellationToken = default)
    {
        var query = _geographies.AsQueryable();
        if (type.HasValue) query = query.Where(g => g.Type == type.Value);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(g => g.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || (g.Code != null && g.Code.Contains(search, StringComparison.OrdinalIgnoreCase)));
        if (hasCoordinates == true) query = query.Where(g => g.Latitude.HasValue && g.Longitude.HasValue);
        else if (hasCoordinates == false) query = query.Where(g => !g.Latitude.HasValue || !g.Longitude.HasValue);
        return Task.FromResult<IReadOnlyList<Geography>>(query.OrderBy(g => g.Name).ToList());
    }
}
