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

public sealed class JobPostingAuthorizationTests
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

    private ValidateJobPublicationService _validateService;

    public JobPostingAuthorizationTests()
    {
        _taxonomyRepo.AddJobFamily(JobFamily.Create("ENG", "Engineering", 1));
        _taxonomyRepo.AddRole(Role.Create("Software Engineer", "software-engineer", 1, 1, true));
        _taxonomyRepo.AddSpecialisation(Specialisation.Create(0, "Backend", "BACKEND"));
        _taxonomyRepo.AddWorkContext(WorkContext.Create(0, "REMOTE", "Remote"));
        _taxonomyRepo.AddSkill(Skill.Create("C#", "c-sharp", 1));

        _validateService = new ValidateJobPublicationService(
            _orgRepo, _membershipRepo, _jobPostingRepo, _jobPostingRoleRepo,
            _taxonomyRepo, _locationRepo, _compensationRepo, _credentialRepo,
            _educationRepo, _skillRepo, _languageRepo, _experienceRepo,
            NullLogger<ValidateJobPublicationService>.Instance);
    }

    #region CreateJobDraft authorization

    [Fact]
    public async Task CreateAsync_NonMember_ReturnsMembershipRequired()
    {
        var creatorId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, memberId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var service = CreateCreateService();
        var request = new CreateJobDraftRequest(
            organisation.Id, creatorId, "Title", "Desc",
            EngagementMode.FullTime, RoleId: 0);

        var result = await service.CreateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(CreateJobDraftErrorCodes.MembershipRequired, result.ErrorCode);
    }

    [Fact]
    public async Task CreateAsync_ViewerRole_ReturnsRoleNotAllowed()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Viewer);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var service = CreateCreateService();
        var request = new CreateJobDraftRequest(
            organisation.Id, creatorId, "Title", "Desc",
            EngagementMode.FullTime, RoleId: 0);

        var result = await service.CreateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(CreateJobDraftErrorCodes.RoleNotAllowed, result.ErrorCode);
    }

    [Fact]
    public async Task CreateAsync_EmptyOrganisationId_ReturnsValidationFailed()
    {
        var creatorId = Guid.NewGuid();
        var service = CreateCreateService();
        var request = new CreateJobDraftRequest(
            Guid.Empty, creatorId, "Title", "Desc",
            EngagementMode.FullTime, RoleId: 0);

        var result = await service.CreateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(CreateJobDraftErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task CreateAsync_EmptyCallerId_ReturnsValidationFailed()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var service = CreateCreateService();
        var request = new CreateJobDraftRequest(
            organisation.Id, Guid.Empty, "Title", "Desc",
            EngagementMode.FullTime, RoleId: 0);

        var result = await service.CreateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(CreateJobDraftErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task CreateAsync_EmptyTitle_ReturnsValidationFailed()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var service = CreateCreateService();
        var request = new CreateJobDraftRequest(
            organisation.Id, creatorId, "", "Desc",
            EngagementMode.FullTime, RoleId: 0);

        var result = await service.CreateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(CreateJobDraftErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task CreateAsync_EmptyDescription_ReturnsValidationFailed()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var service = CreateCreateService();
        var request = new CreateJobDraftRequest(
            organisation.Id, creatorId, "Title", "",
            EngagementMode.FullTime, RoleId: 0);

        var result = await service.CreateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(CreateJobDraftErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task CreateAsync_NonExistentOrganisation_ReturnsMembershipRequired()
    {
        var creatorId = Guid.NewGuid();
        var service = CreateCreateService();
        var request = new CreateJobDraftRequest(
            Guid.NewGuid(), creatorId, "Title", "Desc",
            EngagementMode.FullTime, RoleId: 0);

        var result = await service.CreateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(CreateJobDraftErrorCodes.MembershipRequired, result.ErrorCode);
    }

    [Fact]
    public async Task CreateAsync_NonExistentRole_ReturnsRoleNotFound()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var service = CreateCreateService();
        var request = new CreateJobDraftRequest(
            organisation.Id, creatorId, "Title", "Desc",
            EngagementMode.FullTime, RoleId: 999);

        var result = await service.CreateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(CreateJobDraftErrorCodes.RoleNotFound, result.ErrorCode);
    }

    [Fact]
    public async Task CreateAsync_NonExistentSpecialisation_ReturnsSpecialisationNotFound()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var service = CreateCreateService();
        var request = new CreateJobDraftRequest(
            organisation.Id, creatorId, "Title", "Desc",
            EngagementMode.FullTime, RoleId: 0, SpecialisationId: 999);

        var result = await service.CreateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(CreateJobDraftErrorCodes.SpecialisationNotFound, result.ErrorCode);
    }

    [Fact]
    public async Task CreateAsync_NonExistentWorkContext_ReturnsWorkContextNotFound()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var service = CreateCreateService();
        var request = new CreateJobDraftRequest(
            organisation.Id, creatorId, "Title", "Desc",
            EngagementMode.FullTime, RoleId: 0, WorkContextId: 999);

        var result = await service.CreateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(CreateJobDraftErrorCodes.WorkContextNotFound, result.ErrorCode);
    }

    [Fact]
    public async Task CreateAsync_NonPositiveVacancyCount_ReturnsValidationFailed()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var service = CreateCreateService();
        var request = new CreateJobDraftRequest(
            organisation.Id, creatorId, "Title", "Desc",
            EngagementMode.FullTime, RoleId: 0, VacancyCount: 0);

        var result = await service.CreateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(CreateJobDraftErrorCodes.ValidationFailed, result.ErrorCode);
    }

    #endregion

    #region UpdateJobDraft authorization

    [Fact]
    public async Task UpdateAsync_NonMember_ReturnsMembershipRequired()
    {
        var (orgId, creatorId, jobId) = await SetupDraftAsync();
        var otherId = Guid.NewGuid();

        var service = CreateUpdateService();
        var request = new UpdateJobDraftRequest(jobId, orgId, otherId, Title: "Updated");

        var result = await service.UpdateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateJobDraftErrorCodes.MembershipRequired, result.ErrorCode);
    }

    [Fact]
    public async Task UpdateAsync_ViewerRole_ReturnsRoleNotAllowed()
    {
        var (orgId, creatorId, jobId) = await SetupDraftAsync();

        var service = CreateUpdateService();
        var request = new UpdateJobDraftRequest(jobId, orgId, creatorId, Title: "Updated");

        // Override membership to Viewer
        var viewerId = Guid.NewGuid();
        var membership = OrganisationMembership.Create(orgId, viewerId, OrganisationRole.Viewer);
        await _membershipRepo.AddAsync(membership);
        await _membershipRepo.SaveChangesAsync();

        // Rebuild service with viewer membership
        var orgRepo = new InMemoryOrganisationRepository();
        var jobRepo = new InMemoryJobPostingRepository();
        var taxonomyRepo = new InMemoryTaxonomyLookupRepository();
        taxonomyRepo.AddJobFamily(JobFamily.Create("ENG", "Engineering", 1));
        taxonomyRepo.AddRole(Role.Create("Software Engineer", "software-engineer", 1, 1, true));

        var updateService = new UpdateJobDraftService(
            orgRepo, _membershipRepo, jobRepo, _jobPostingRoleRepo, taxonomyRepo,
            Mock.Of<IJobDraftLocationStore>(),
            Mock.Of<IJobDraftRequirementReferences>(),
            Mock.Of<IJobDraftRequirementStore>(),
            NullLogger<UpdateJobDraftService>.Instance);

        // Need to create org and job in the new repos
        var organisation = Organisation.Create("Test Corp", "Private Limited");
        var viewerMembership = OrganisationMembership.Create(organisation.Id, viewerId, OrganisationRole.Viewer);
        await orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(viewerMembership);
        await orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(organisation.Id, "Title", "Description", EngagementMode.FullTime);
        await jobRepo.AddAsync(jobPosting);
        await jobRepo.SaveChangesAsync();

        var req = new UpdateJobDraftRequest(jobPosting.Id, organisation.Id, viewerId, Title: "Updated");
        var result = await updateService.UpdateAsync(req);

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateJobDraftErrorCodes.RoleNotAllowed, result.ErrorCode);
    }

    [Fact]
    public async Task UpdateAsync_WrongOrganisation_ReturnsMembershipRequired()
    {
        var (orgId, creatorId, jobId) = await SetupDraftAsync();
        var otherOrgId = Guid.NewGuid();

        var service = CreateUpdateService();
        var request = new UpdateJobDraftRequest(jobId, otherOrgId, creatorId, Title: "Updated");

        var result = await service.UpdateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateJobDraftErrorCodes.MembershipRequired, result.ErrorCode);
    }

    [Fact]
    public async Task UpdateAsync_NonExistentJob_ReturnsJobPostingNotFound()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var service = CreateUpdateService();
        var request = new UpdateJobDraftRequest(Guid.NewGuid(), organisation.Id, creatorId, Title: "Updated");

        var result = await service.UpdateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateJobDraftErrorCodes.JobPostingNotFound, result.ErrorCode);
    }

    [Fact]
    public async Task UpdateAsync_EmptyJobPostingId_ReturnsValidationFailed()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var service = CreateUpdateService();
        var request = new UpdateJobDraftRequest(Guid.Empty, organisation.Id, creatorId, Title: "Updated");

        var result = await service.UpdateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateJobDraftErrorCodes.ValidationFailed, result.ErrorCode);
    }

    #endregion

    #region ValidateJobPublication authorization

    [Fact]
    public async Task ValidateAsync_NonMember_ReturnsMembershipRequired()
    {
        var creatorId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, otherId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(organisation.Id, "Test", "Description", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        await _locationRepo.AddAsync(JobLocation.Create(jobPosting.Id, addressLine1: "123 Main St", isPrimary: true));
        await _locationRepo.SaveChangesAsync();

        var request = new ValidateJobPublicationRequest(jobPosting.Id, organisation.Id, creatorId);
        var result = await _validateService.ValidateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidateJobPublicationErrorCodes.MembershipRequired, result.ErrorCode);
    }

    [Fact]
    public async Task ValidateAsync_ViewerRole_ReturnsRoleNotAllowed()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Viewer);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(organisation.Id, "Test", "Description", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        await _locationRepo.AddAsync(JobLocation.Create(jobPosting.Id, addressLine1: "123 Main St", isPrimary: true));
        await _locationRepo.SaveChangesAsync();

        var service = CreateValidateService();
        var request = new ValidateJobPublicationRequest(jobPosting.Id, organisation.Id, creatorId);
        var result = await service.ValidateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(ValidateJobPublicationErrorCodes.RoleNotAllowed, result.ErrorCode);
    }

    #endregion

    #region Helpers

    private async Task<(Guid orgId, Guid creatorId, Guid jobId)> SetupDraftAsync()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var jobPosting = JobPosting.Create(organisation.Id, "Title", "Description", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        return (organisation.Id, creatorId, jobPosting.Id);
    }

    private CreateJobDraftService CreateCreateService()
    {
        return new CreateJobDraftService(
            _orgRepo, _membershipRepo, _jobPostingRepo, _jobPostingRoleRepo, _taxonomyRepo,
            Mock.Of<IJobDraftLocationStore>(),
            Mock.Of<IJobDraftRequirementReferences>(),
            NullLogger<CreateJobDraftService>.Instance);
    }

    private UpdateJobDraftService CreateUpdateService()
    {
        return new UpdateJobDraftService(
            _orgRepo, _membershipRepo, _jobPostingRepo, _jobPostingRoleRepo, _taxonomyRepo,
            Mock.Of<IJobDraftLocationStore>(),
            Mock.Of<IJobDraftRequirementReferences>(),
            Mock.Of<IJobDraftRequirementStore>(),
            NullLogger<UpdateJobDraftService>.Instance);
    }

    private ValidateJobPublicationService CreateValidateService()
    {
        return new ValidateJobPublicationService(
            _orgRepo, _membershipRepo, _jobPostingRepo, _jobPostingRoleRepo,
            _taxonomyRepo, _locationRepo, _compensationRepo, _credentialRepo,
            _educationRepo, _skillRepo, _languageRepo, _experienceRepo,
            NullLogger<ValidateJobPublicationService>.Instance);
    }

    // Reuse the in-memory repositories from ImplementTests.cs
    private sealed class InMemoryOrganisationRepository : IOrganisationRepository
    {
        private readonly Dictionary<Guid, Organisation> _orgs = new();
        public int SaveChangesCount { get; private set; }

        public Task AddAsync(Organisation organisation, CancellationToken ct = default) { _orgs[organisation.Id] = organisation; return Task.CompletedTask; }
        public Task<Organisation?> GetByIdAsync(Guid id, CancellationToken ct = default) { _orgs.TryGetValue(id, out var o); return Task.FromResult(o); }
        public Task<IReadOnlyList<Organisation>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Organisation>>(ids.Where(_orgs.ContainsKey).Select(id => _orgs[id]).ToList());
        public Task<IReadOnlyList<Organisation>> GetAllAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Organisation>>(_orgs.Values.ToList());
        public Task<bool> IsUserOrganisationMemberAsync(Guid organisationId, Guid userAccountId, CancellationToken cancellationToken = default)
        {
            // This fake repository doesn't have membership data, so we return false.
            // The tests that use this repository likely don't call this method, or if they do,
            // they expect a specific behavior. For now, we return false to satisfy the interface.
            return Task.FromResult(false);
        }
        public Task SaveChangesAsync(CancellationToken ct = default) { SaveChangesCount++; return Task.CompletedTask; }
    }

    private sealed class InMemoryOrganisationMembershipRepository : IOrganisationMembershipRepository
    {
        private readonly List<OrganisationMembership> _memberships = new();
        public int SaveChangesCount { get; private set; }

        public Task AddAsync(OrganisationMembership m, CancellationToken ct = default) { _memberships.Add(m); return Task.CompletedTask; }
        public Task<OrganisationMembership?> GetAsync(Guid orgId, Guid userId, CancellationToken ct = default) { var m = _memberships.FirstOrDefault(x => x.OrganisationId == orgId && x.UserAccountId == userId); return Task.FromResult(m); }
        public Task<IReadOnlyList<OrganisationMembership>> GetByUserAccountIdAsync(Guid userId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<OrganisationMembership>>(_memberships.Where(x => x.UserAccountId == userId).ToList());
        public Task<IReadOnlyList<OrganisationMembership>> GetByOrganisationIdAsync(Guid orgId, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<OrganisationMembership>>(_memberships.Where(x => x.OrganisationId == orgId).ToList());
        public Task SaveChangesAsync(CancellationToken ct = default) { SaveChangesCount++; return Task.CompletedTask; }
    }

    private sealed class InMemoryJobPostingRepository : IJobPostingRepository
    {
        private readonly Dictionary<Guid, JobPosting> _postings = new();
        public int SaveChangesCount { get; private set; }

        public Task AddAsync(JobPosting p, CancellationToken ct = default) { _postings[p.Id] = p; return Task.CompletedTask; }
        public Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken ct = default) { _postings.TryGetValue(id, out var p); return Task.FromResult(p); }
        public Task<IReadOnlyList<JobPosting>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<JobPosting>>(ids.Where(_postings.ContainsKey).Select(id => _postings[id]).ToList());
        public Task<IReadOnlyList<JobPosting>> GetAllAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<JobPosting>>(_postings.Values.ToList());
        public Task SaveChangesAsync(CancellationToken ct = default) { SaveChangesCount++; return Task.CompletedTask; }
    }

    private sealed class InMemoryJobPostingRoleRepository : IJobPostingRoleRepository
    {
        private readonly Dictionary<Guid, JobPostingRole> _roles = new();
        public int SaveChangesCount { get; private set; }

        public Task AddAsync(JobPostingRole r, CancellationToken ct = default) { _roles[r.JobPostingId] = r; return Task.CompletedTask; }
        public Task<JobPostingRole?> GetByIdAsync(Guid id, CancellationToken ct = default) { _roles.TryGetValue(id, out var r); return Task.FromResult(r); }
        public Task<JobPostingRole?> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken ct = default) => Task.FromResult(_roles.Values.FirstOrDefault(r => r.JobPostingId == jobPostingId));
        public Task<IReadOnlyList<JobPostingRole>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<JobPostingRole>>(ids.Where(_roles.ContainsKey).Select(id => _roles[id]).ToList());
        public Task<IReadOnlyList<JobPostingRole>> GetAllAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<JobPostingRole>>(_roles.Values.ToList());
        public Task SaveChangesAsync(CancellationToken ct = default) { SaveChangesCount++; return Task.CompletedTask; }
    }

    private sealed class InMemoryTaxonomyLookupRepository : ITaxonomyLookupRepository
    {
        private readonly List<JobFamily> _families = new();
        private readonly List<Role> _roles = new();
        private readonly List<Specialisation> _specialisations = new();
        private readonly List<WorkContext> _contexts = new();
        private readonly List<Skill> _skills = new();

        public void AddJobFamily(JobFamily f) => _families.Add(f);
        public void AddRole(Role r) => _roles.Add(r);
        public void AddSpecialisation(Specialisation s) => _specialisations.Add(s);
        public void AddWorkContext(WorkContext w) => _contexts.Add(w);
        public void AddSkill(Skill s) => _skills.Add(s);

        public Task<IReadOnlyList<JobFamily>> GetJobFamiliesAsync(long? tv = null, string? s = null, bool? a = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<JobFamily>>(_families.ToList());
        public Task<IReadOnlyList<Role>> GetRolesAsync(long? jf = null, long? tv = null, string? s = null, bool? a = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Role>>(_roles.ToList());
        public Task<IReadOnlyList<Specialisation>> GetSpecialisationsAsync(long? r = null, string? s = null, bool? a = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Specialisation>>(_specialisations.ToList());
        public Task<IReadOnlyList<WorkContext>> GetWorkContextsAsync(long? r = null, string? s = null, bool? a = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<WorkContext>>(_contexts.ToList());
        public Task<IReadOnlyList<Skill>> GetSkillsAsync(long? tv = null, string? s = null, bool? a = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Skill>>(_skills.ToList());
        public Task<IReadOnlyList<TaxonomyVersion>> GetTaxonomyVersionsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<TaxonomyVersion>>(new List<TaxonomyVersion>());
        public Task<IReadOnlyList<Geography>> GetGeographiesAsync(GeographyType? t = null, string? s = null, bool? c = null, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Geography>>(new List<Geography>());
    }
#endregion
}
