using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E05;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E05;

public sealed class JobPublicationEventServiceTests
{
    private readonly InMemoryOrganisationRepository _orgRepo = new();
    private readonly InMemoryOrganisationMembershipRepository _membershipRepo = new();
    private readonly InMemoryJobPostingRepository _jobPostingRepo = new();
    private readonly InMemoryJobPublicationEventRepository _eventRepo = new();

    private readonly RecordJobPublicationEventService _recordService;
    private readonly GetJobPublicationHistoryService _historyService;

    public JobPublicationEventServiceTests()
    {
        _recordService = new RecordJobPublicationEventService(
            _jobPostingRepo,
            _eventRepo,
            NullLogger<RecordJobPublicationEventService>.Instance);

        _historyService = new GetJobPublicationHistoryService(
            _orgRepo,
            _membershipRepo,
            _jobPostingRepo,
            _eventRepo,
            NullLogger<GetJobPublicationHistoryService>.Instance);
    }

    [Fact]
    public async Task RecordAsync_HappyPath_CreatesAndPersistsEvent()
    {
        var jobPosting = JobPosting.Create(
            Guid.NewGuid(), "Test Title", "Test Desc", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);

        var request = new RecordJobPublicationEventRequest(
            jobPosting.Id, JobPublicationEventType.Publish);

        var result = await _recordService.RecordAsync(request);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.EventId);
        Assert.Equal(jobPosting.Id, result.JobPostingId);
        Assert.Equal(JobPublicationEventType.Publish, result.EventType);
    }

    [Fact]
    public async Task RecordAsync_EmptyJobPostingId_ReturnsValidationFailed()
    {
        var request = new RecordJobPublicationEventRequest(
            Guid.Empty, JobPublicationEventType.Publish);

        var result = await _recordService.RecordAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(RecordJobPublicationEventErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task RecordAsync_JobPostingNotFound_ReturnsJobPostingNotFound()
    {
        var request = new RecordJobPublicationEventRequest(
            Guid.NewGuid(), JobPublicationEventType.Publish);

        var result = await _recordService.RecordAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(RecordJobPublicationEventErrorCodes.JobPostingNotFound, result.ErrorCode);
    }

    [Fact]
    public async Task RecordAsync_AllEventTypes_AreValid()
    {
        var jobPosting = JobPosting.Create(
            Guid.NewGuid(), "Test Title", "Test Desc", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);

        foreach (JobPublicationEventType eventType in Enum.GetValues<JobPublicationEventType>())
        {
            var request = new RecordJobPublicationEventRequest(jobPosting.Id, eventType);
            var result = await _recordService.RecordAsync(request);

            Assert.True(result.IsSuccess, $"EventType {eventType} should be valid");
            Assert.Equal(eventType, result.EventType);
        }
    }

    [Fact]
    public async Task GetHistoryAsync_HappyPath_ReturnsHistory()
    {
        var userId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", organisationType: "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, userId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);

        var jobPosting = JobPosting.Create(
            organisation.Id, "Test Title", "Test Desc", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);

        await _recordService.RecordAsync(new RecordJobPublicationEventRequest(
            jobPosting.Id, JobPublicationEventType.Publish));
        await _recordService.RecordAsync(new RecordJobPublicationEventRequest(
            jobPosting.Id, JobPublicationEventType.Pause));
        await _recordService.RecordAsync(new RecordJobPublicationEventRequest(
            jobPosting.Id, JobPublicationEventType.Resume));

        var request = new GetJobPublicationHistoryRequest(
            jobPosting.Id, organisation.Id, userId);

        var result = await _historyService.GetHistoryAsync(request);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.History);
        Assert.Equal(3, result.History!.Count);
    }

    [Fact]
    public async Task GetHistoryAsync_NonMember_ReturnsMembershipRequired()
    {
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", organisationType: "Private Limited");
        await _orgRepo.AddAsync(organisation);

        var jobPosting = JobPosting.Create(
            orgId, "Test Title", "Test Desc", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);

        var request = new GetJobPublicationHistoryRequest(
            jobPosting.Id, organisation.Id, userId);

        var result = await _historyService.GetHistoryAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(GetJobPublicationHistoryErrorCodes.MembershipRequired, result.ErrorCode);
    }

    [Fact]
    public async Task GetHistoryAsync_ViewerRole_ReturnsRoleNotAllowed()
    {
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", organisationType: "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, userId, OrganisationRole.Viewer);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);

        var jobPosting = JobPosting.Create(
            orgId, "Test Title", "Test Desc", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);

        var request = new GetJobPublicationHistoryRequest(
            jobPosting.Id, organisation.Id, userId);

        var result = await _historyService.GetHistoryAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(GetJobPublicationHistoryErrorCodes.RoleNotAllowed, result.ErrorCode);
    }

    [Fact]
    public async Task GetHistoryAsync_JobNotFound_ReturnsJobPostingNotFound()
    {
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", organisationType: "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, userId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);

        var request = new GetJobPublicationHistoryRequest(
            Guid.NewGuid(), organisation.Id, userId);

        var result = await _historyService.GetHistoryAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(GetJobPublicationHistoryErrorCodes.JobPostingNotFound, result.ErrorCode);
    }

    [Fact]
    public async Task GetHistoryAsync_WrongOrganisation_ReturnsValidationFailed()
    {
        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var organisation = Organisation.Create("Test Corp", organisationType: "Private Limited");
        var membership = OrganisationMembership.Create(organisation.Id, userId, OrganisationRole.Owner);
        await _orgRepo.AddAsync(organisation);
        await _membershipRepo.AddAsync(membership);

        var jobPosting = JobPosting.Create(
            Guid.NewGuid(), "Test Title", "Test Desc", EngagementMode.FullTime);
        await _jobPostingRepo.AddAsync(jobPosting);

        var request = new GetJobPublicationHistoryRequest(
            jobPosting.Id, organisation.Id, userId);

        var result = await _historyService.GetHistoryAsync(request);

        Assert.False(result.IsSuccess);
        Assert.Equal(GetJobPublicationHistoryErrorCodes.ValidationFailed, result.ErrorCode);
    }
}

public class InMemoryJobPublicationEventRepository : IJobPublicationEventRepository
{
    private readonly List<JobPublicationEvent> _events = new();

    public Task AddAsync(JobPublicationEvent @event, CancellationToken cancellationToken = default)
    {
        _events.Add(@event);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<JobPublicationEvent>> GetByJobPostingIdAsync(
        Guid jobPostingId, CancellationToken cancellationToken = default)
    {
        var list = _events.Where(e => e.JobPostingId == jobPostingId).ToList();
        return Task.FromResult<IReadOnlyList<JobPublicationEvent>>(list);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}
