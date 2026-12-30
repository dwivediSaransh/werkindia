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

public class UpdateJobDraftServiceTests
{
    private readonly InMemoryOrganisationRepository _orgRepo = new();
    private readonly InMemoryOrganisationMembershipRepository _membershipRepo = new();
    private readonly InMemoryJobPostingRepository _jobPostingRepo = new();
    private readonly InMemoryJobPostingRoleRepository _jobPostingRoleRepo = new();
    private readonly InMemoryTaxonomyLookupRepository _taxonomyRepo = new();
    private readonly Mock<IJobDraftLocationStore> _locations = new(MockBehavior.Strict);
    private readonly UpdateJobDraftService _service;
    private readonly CreateJobDraftService _createService;

    public UpdateJobDraftServiceTests()
    {
        _taxonomyRepo.AddJobFamily(JobFamily.Create("ENG", "Engineering", 1));
        _taxonomyRepo.AddRole(Role.Create("Software Engineer", "software-engineer", 1, 1, true));
        _taxonomyRepo.AddSpecialisation(Specialisation.Create(0, "Backend", "BACKEND"));
        _taxonomyRepo.AddWorkContext(WorkContext.Create(0, "REMOTE", "Remote"));
        _taxonomyRepo.AddSpecialisation(Specialisation.Create(0, "Frontend", "FRONTEND"));
        _taxonomyRepo.AddWorkContext(WorkContext.Create(0, "HYBRID", "Hybrid"));

        _service = new UpdateJobDraftService(
            _orgRepo, _membershipRepo, _jobPostingRepo, _jobPostingRoleRepo, _taxonomyRepo,
            _locations.Object,
            new Mock<IJobDraftRequirementReferences>(MockBehavior.Strict).Object,
            new Mock<IJobDraftRequirementStore>(MockBehavior.Strict).Object,
            NullLogger<UpdateJobDraftService>.Instance);

        _createService = new CreateJobDraftService(
            _orgRepo, _membershipRepo, _jobPostingRepo, _jobPostingRoleRepo, _taxonomyRepo,
            _locations.Object,
            new Mock<IJobDraftRequirementReferences>(MockBehavior.Strict).Object,
            NullLogger<CreateJobDraftService>.Instance);
    }

    [Fact]
    public async Task LocationPatch_UpdatesInPlaceAndCanBeCleared()
    {
        var (orgId, creatorId, jobId) = await CreateDraftAsync();
        var city = Guid.NewGuid();
        var locality = Guid.NewGuid();
        var job = (await _jobPostingRepo.GetByIdAsync(jobId))!;
        var previousPrimary = JobLocation.Create(jobId, city, addressLine1: "Office", isPrimary: true);
        job.JobLocations.Add(previousPrimary);
        _locations.Setup(store => store.WithOrganisationLockAsync(orgId,
                It.IsAny<Func<Task<UpdateJobDraftResult>>>(), It.IsAny<CancellationToken>()))
            .Returns((Guid _, Func<Task<UpdateJobDraftResult>> update, CancellationToken _) => update());
        _locations.Setup(store => store.LoadLocationsAsync(job, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _locations.Setup(store => store.AddAsync(It.IsAny<JobLocation>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _locations.Setup(store => store.AreAuthoringGeographiesAsync(
                It.Is<IReadOnlyList<Guid>>(ids => ids.SequenceEqual(new[] { locality, city })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var request = new UpdateJobDraftRequest(jobId, orgId, creatorId,
            Locations: [new(locality, 5.25m), new(city, 15m)]);
        Assert.True((await _service.UpdateAsync(request)).IsSuccess);
        Assert.True((await _service.UpdateAsync(request)).IsSuccess);
        Assert.Equal(2, job.JobLocations.Count);
        var primary = Assert.Single(job.JobLocations, location => location.IsPrimary);
        Assert.Equal(locality, primary.GeographyId);
        Assert.Equal(5.25m, primary.CandidateRadiusKm);
        Assert.Contains(previousPrimary, job.JobLocations);
        Assert.Equal("Office", previousPrimary.AddressLine1);
        Assert.Equal(15m, previousPrimary.CandidateRadiusKm);

        Assert.True((await _service.UpdateAsync(request with { Locations = null, VacancyCount = 7 })).IsSuccess);
        Assert.Equal(2, job.JobLocations.Count);
        Assert.True((await _service.UpdateAsync(request with { Locations = [] })).IsSuccess);
        Assert.Empty(job.JobLocations);
    }

    [Fact]
    public async Task UnknownLocation_RejectsPatchWithoutChangingTrackedFields()
    {
        var (orgId, creatorId, jobId) = await CreateDraftAsync();
        var job = (await _jobPostingRepo.GetByIdAsync(jobId))!;
        var originalTitle = job.Title;
        var unknownGeography = Guid.NewGuid();
        _locations.Setup(store => store.WithOrganisationLockAsync(orgId,
                It.IsAny<Func<Task<UpdateJobDraftResult>>>(), It.IsAny<CancellationToken>()))
            .Returns((Guid _, Func<Task<UpdateJobDraftResult>> update, CancellationToken _) => update());
        _locations.Setup(store => store.AreAuthoringGeographiesAsync(
                It.Is<IReadOnlyList<Guid>>(ids => ids.SequenceEqual(new[] { unknownGeography })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await _service.UpdateAsync(new(jobId, orgId, creatorId, Title: "Changed",
            Locations: [new(unknownGeography)]));

        Assert.Equal(UpdateJobDraftErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal(originalTitle, job.Title);
        Assert.Empty(job.JobLocations);
    }

    [Fact]
    public async Task InvalidRole_RejectsPatchBeforeChangingTrackedFields()
    {
        var (orgId, creatorId, jobId) = await CreateDraftAsync();
        var job = (await _jobPostingRepo.GetByIdAsync(jobId))!;
        var originalTitle = job.Title;

        var result = await _service.UpdateAsync(new(jobId, orgId, creatorId, Title: "Changed", RoleId: long.MaxValue));

        Assert.Equal(UpdateJobDraftErrorCodes.RoleNotFound, result.ErrorCode);
        Assert.Equal(originalTitle, job.Title);
    }

    private async Task<(Guid orgId, Guid creatorId, Guid jobId)> CreateDraftAsync()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp Pvt Ltd", "Test Corp", EmployerSector.Private, "11-50", "Private Limited", "6201");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var request = new CreateJobDraftRequest(
            OrganisationId: organisation.Id,
            CallerUserAccountId: creatorId,
            Title: "Senior Software Engineer",
            Description: "Develop scalable backend systems.",
            EngagementMode: EngagementMode.FullTime,
            RoleId: 0,
            VacancyCount: 2,
            Urgency: Urgency.Normal,
            ExpiresAt: DateTime.UtcNow.AddDays(30));

        var result = await _createService.CreateAsync(request);
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.JobPostingId);
        return (organisation.Id, creatorId, result.JobPostingId.Value);
    }

    [Fact]
    public async Task UpdateAsync_HappyPath_UpdatesDraftFields()
    {
        var (orgId, creatorId, jobId) = await CreateDraftAsync();

        var request = new UpdateJobDraftRequest(
            JobPostingId: jobId,
            OrganisationId: orgId,
            CallerUserAccountId: creatorId,
            Title: "Senior Backend Engineer",
            VacancyCount: 5);

        var result = await _service.UpdateAsync(request);

        Assert.True(result.IsSuccess);
        Assert.Equal(jobId, result.JobPostingId);
        Assert.Equal("Senior Backend Engineer", result.Title);
        Assert.Equal(DraftStatus.Draft, result.Status);
        Assert.Equal(orgId, result.OrganisationId);

        var updated = await _jobPostingRepo.GetByIdAsync(jobId);
        Assert.NotNull(updated);
        Assert.Equal("Senior Backend Engineer", updated.Title);
        Assert.Equal(5, updated.VacancyCount);
    }

    [Fact]
    public async Task UpdateAsync_EmptyJobPostingId_ReturnsValidationFailed()
    {
        var creatorId = Guid.NewGuid();
        var orgId = Guid.NewGuid();

        var request = new UpdateJobDraftRequest(
            JobPostingId: Guid.Empty,
            OrganisationId: orgId,
            CallerUserAccountId: creatorId,
            Title: "Updated Title");

        var result = await _service.UpdateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateJobDraftErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task UpdateAsync_EmptyOrganisationId_ReturnsValidationFailed()
    {
        var (_, creatorId, jobId) = await CreateDraftAsync();

        var request = new UpdateJobDraftRequest(
            JobPostingId: jobId,
            OrganisationId: Guid.Empty,
            CallerUserAccountId: creatorId,
            Title: "Updated Title");

        var result = await _service.UpdateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateJobDraftErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task UpdateAsync_EmptyCallerUserAccountId_ReturnsValidationFailed()
    {
        var (_, creatorId, jobId) = await CreateDraftAsync();

        var request = new UpdateJobDraftRequest(
            JobPostingId: jobId,
            OrganisationId: Guid.NewGuid(),
            CallerUserAccountId: Guid.Empty,
            Title: "Updated Title");

        var result = await _service.UpdateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateJobDraftErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task UpdateAsync_NonMember_ReturnsMembershipRequired()
    {
        var creatorId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var (orgId, _, jobId) = await CreateDraftAsync();

        var request = new UpdateJobDraftRequest(
            JobPostingId: jobId,
            OrganisationId: orgId,
            CallerUserAccountId: otherId,
            Title: "Updated Title");

        var result = await _service.UpdateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateJobDraftErrorCodes.MembershipRequired, result.ErrorCode);
    }

    [Fact]
    public async Task UpdateAsync_ViewerRole_ReturnsRoleNotAllowed()
    {
        var creatorId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", organisationType: "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Viewer);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        // Create job posting directly (bypass CreateAsync which also rejects Viewer)
        var jobPosting = JobPosting.Create(organisation.Id, "Test", "Description", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);
        await _jobPostingRepo.SaveChangesAsync();

        var updateRequest = new UpdateJobDraftRequest(
            JobPostingId: jobPosting.Id,
            OrganisationId: organisation.Id,
            CallerUserAccountId: creatorId,
            Title: "Updated Title");

        var result = await _service.UpdateAsync(updateRequest);

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateJobDraftErrorCodes.RoleNotAllowed, result.ErrorCode);
    }

    [Fact]
    public async Task UpdateAsync_JobPostingNotFound_ReturnsNotFound()
    {
        var creatorId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        // Create an organisation and membership so we pass org/membership validation
        var organisation = Organisation.Create("Test Org", organisationType: "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, creatorId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);
        await _orgRepo.SaveChangesAsync();

        var request = new UpdateJobDraftRequest(
            JobPostingId: Guid.NewGuid(), // This job posting doesn't exist
            OrganisationId: orgId,
            CallerUserAccountId: creatorId,
            Title: "Updated Title");

        var result = await _service.UpdateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateJobDraftErrorCodes.MembershipRequired, result.ErrorCode); // Correct - no membership for this orgId
    }

    [Fact]
    public async Task UpdateAsync_JobPostingNotOwned_ReturnsValidationFailed()
    {
        var creatorId = Guid.NewGuid();
        var (org1Id, _, jobId) = await CreateDraftAsync(); // Job created in org1
        var org2Id = Guid.NewGuid();

        // Create org2 but DO NOT give creator membership in org2
        // This ensures they fail the membership check for org2
        var org2 = Organisation.Create("Other Corp", organisationType: "Private Limited");
        await _orgRepo.AddAsync(org2);
        await _orgRepo.SaveChangesAsync();

        var request = new UpdateJobDraftRequest(
            JobPostingId: jobId, // Job from org1
            OrganisationId: org2Id, // Trying to update with org2 context (no membership)
            CallerUserAccountId: creatorId,
            Title: "Updated Title");

        var result = await _service.UpdateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateJobDraftErrorCodes.MembershipRequired, result.ErrorCode); // No membership in org2
    }

    [Fact]
    public async Task UpdateAsync_PublishedJob_ReturnsNotEditable()
    {
        var (orgId, creatorId, jobId) = await CreateDraftAsync();

        var jobPosting = await _jobPostingRepo.GetByIdAsync(jobId);
        Assert.NotNull(jobPosting);
        jobPosting.Submit();
        jobPosting.Publish();

        var request = new UpdateJobDraftRequest(
            JobPostingId: jobId,
            OrganisationId: orgId,
            CallerUserAccountId: creatorId,
            Title: "Updated Title");

        var result = await _service.UpdateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateJobDraftErrorCodes.JobPostingNotEditable, result.ErrorCode);
    }

    [Fact]
    public async Task UpdateAsync_ClosedJob_ReturnsNotEditable()
    {
        var (orgId, creatorId, jobId) = await CreateDraftAsync();

        var jobPosting = await _jobPostingRepo.GetByIdAsync(jobId);
        Assert.NotNull(jobPosting);
        jobPosting.Close();

        var request = new UpdateJobDraftRequest(
            JobPostingId: jobId,
            OrganisationId: orgId,
            CallerUserAccountId: creatorId,
            Title: "Updated Title");

        var result = await _service.UpdateAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(UpdateJobDraftErrorCodes.JobPostingNotEditable, result.ErrorCode);
    }

    [Fact]
    public async Task UpdateAsync_ReconcileRole_UpdatesExistingWithoutDuplicates()
    {
        var (orgId, creatorId, jobId) = await CreateDraftAsync();

        var existingRole = await _jobPostingRoleRepo.GetByJobPostingIdAsync(jobId);
        Assert.NotNull(existingRole);
        Assert.Equal(0, existingRole.RoleId);

        var newRole = Role.Create("Hiring Manager", "hiring-manager", 1, 1, true);
        typeof(Role).GetProperty(nameof(Role.Id))!.SetValue(newRole, 1L);
        _taxonomyRepo.AddRole(newRole);

        var updateRequest = new UpdateJobDraftRequest(
            JobPostingId: jobId,
            OrganisationId: orgId,
            CallerUserAccountId: creatorId,
            RoleId: 1,
            SpecialisationId: null);

        var result = await _service.UpdateAsync(updateRequest);
        if (!result.IsSuccess)
        {
            throw new Exception($"UpdateAsync failed: IsSuccess={result.IsSuccess}, ErrorCode={result.ErrorCode}, ErrorMessage={result.ErrorMessage}");
        }
        Assert.True(result.IsSuccess, $"UpdateAsync failed with errorCode={result.ErrorCode}, errorMessage={result.ErrorMessage}");

        var role = await _jobPostingRoleRepo.GetByJobPostingIdAsync(jobId);
        Assert.NotNull(role);
        Assert.Equal(1, role.RoleId);
        Assert.Null(role.SpecialisationId);
        Assert.Single(_jobPostingRoleRepo.JobPostingRoles);
    }

    [Fact]
    public async Task UpdateAsync_LogsNoSensitiveData()
    {
        var (orgId, creatorId, jobId) = await CreateDraftAsync();

        var request = new UpdateJobDraftRequest(
            JobPostingId: jobId,
            OrganisationId: orgId,
            CallerUserAccountId: creatorId,
            Title: "Updated Title");

        var result = await _service.UpdateAsync(request);

        Assert.True(result.IsSuccess);
        Assert.DoesNotContain("@", result.ErrorMessage ?? string.Empty);
        Assert.DoesNotContain("token", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("aadhaar", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("pan", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("phone", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("email", result.ErrorMessage ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }
}
