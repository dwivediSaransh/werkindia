using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E10.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E10;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using InterviewType = IndiaWorks.Domain.E10.InterviewType;

namespace IndiaWorks.Application.Tests.E10;

public sealed class InterviewSchedulingServiceTests
{
    private sealed class InMemoryInterviewSchedulingRepository : IInterviewSchedulingRepository
    {
        public readonly Dictionary<Guid, Interview> Interviews = new();
        public readonly Dictionary<Guid, CandidateApplication> Applications = new();
        public readonly HashSet<(Guid OrgId, Guid UserId)> Memberships = new();

        public Task<Interview?> GetByIdAsync(Guid interviewId, CancellationToken ct = default)
        {
            Interviews.TryGetValue(interviewId, out var interview);
            return Task.FromResult(interview);
        }

        public Task<IReadOnlyList<Interview>> GetByApplicationIdAsync(Guid applicationId, CancellationToken ct = default)
        {
            var list = Interviews.Values
                .Where(i => i.CandidateApplicationId == applicationId)
                .OrderBy(i => i.ScheduledStartAt)
                .ToList();
            return Task.FromResult<IReadOnlyList<Interview>>(list);
        }

        public Task<IReadOnlyList<Interview>> GetByOrganisationIdAsync(Guid organisationId, CancellationToken ct = default)
        {
            var list = Interviews.Values
                .Where(i => i.OrganisationId == organisationId)
                .OrderBy(i => i.ScheduledStartAt)
                .ToList();
            return Task.FromResult<IReadOnlyList<Interview>>(list);
        }

        public Task<CandidateApplication?> GetApplicationWithJobAsync(Guid applicationId, CancellationToken ct = default)
        {
            Applications.TryGetValue(applicationId, out var app);
            return Task.FromResult(app);
        }

        public Task<bool> IsUserOrganisationMemberAsync(Guid organisationId, Guid userAccountId, CancellationToken ct = default)
        {
            return Task.FromResult(Memberships.Contains((organisationId, userAccountId)));
        }

        public Task AddAsync(Interview interview, CancellationToken ct = default)
        {
            Interviews[interview.Id] = interview;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Interview interview, CancellationToken ct = default)
        {
            Interviews[interview.Id] = interview;
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken ct = default)
        {
            return Task.CompletedTask;
        }
    }

    private readonly InMemoryInterviewSchedulingRepository _repository;
    private readonly InterviewSchedulingService _service;
    private readonly Guid _orgId = Guid.NewGuid();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _candidateId = Guid.NewGuid();
    private readonly CandidateApplication _application;
    private readonly JobPosting _jobPosting;

    public InterviewSchedulingServiceTests()
    {
        _repository = new InMemoryInterviewSchedulingRepository();
        _service = new InterviewSchedulingService(_repository, NullLogger<InterviewSchedulingService>.Instance);

        // Seed membership
        _repository.Memberships.Add((_orgId, _userId));

        // Seed job posting and application
        _jobPosting = JobPosting.Create(_orgId, "Machinist", "Precision parts", EngagementMode.FullTime, 2);
        _application = CandidateApplication.Create(_candidateId, _jobPosting.Id);

        // Attach navigation for in-memory repository
        typeof(CandidateApplication).GetProperty(nameof(CandidateApplication.JobPosting), BindingFlags.Public | BindingFlags.Instance)?
            .SetValue(_application, _jobPosting);

        _repository.Applications[_application.Id] = _application;
    }

    [Fact]
    public async Task ScheduleInterview_HappyPath_ReturnsSuccessAndPersists()
    {
        var start = DateTime.UtcNow.AddDays(2);
        var end = start.AddHours(1);

        var request = new ScheduleInterviewRequest(
            OrganisationId: _orgId,
            ApplicationId: _application.Id,
            ScheduledByUserAccountId: _userId,
            InterviewType: InterviewType.Video,
            StartAt: start,
            EndAt: end,
            Timezone: "Asia/Kolkata",
            LocationText: "https://meet.google.com/test",
            Notes: "Round 1 Interview");

        var result = await _service.ScheduleInterviewAsync(request);

        Assert.True(result.Success);
        Assert.Null(result.ErrorCode);
        Assert.NotNull(result.Interview);
        Assert.Equal(_application.Id, result.Interview.ApplicationId);
        Assert.Equal(_orgId, result.Interview.OrganisationId);
        Assert.Equal(InterviewType.Video, result.Interview.InterviewType);
        Assert.Equal(InterviewStatus.Scheduled, result.Interview.Status);
        Assert.Equal("Round 1 Interview", result.Interview.Notes);

        Assert.Single(_repository.Interviews);
    }

    [Fact]
    public async Task ScheduleInterview_WhenCallerNotMember_ReturnsForbidden()
    {
        var unauthUserId = Guid.NewGuid();
        var request = new ScheduleInterviewRequest(
            OrganisationId: _orgId,
            ApplicationId: _application.Id,
            ScheduledByUserAccountId: unauthUserId,
            InterviewType: InterviewType.Phone,
            StartAt: DateTime.UtcNow.AddDays(1));

        var result = await _service.ScheduleInterviewAsync(request);

        Assert.False(result.Success);
        Assert.Equal(InterviewSchedulingErrorCodes.Forbidden, result.ErrorCode);
    }

    [Fact]
    public async Task ScheduleInterview_WhenApplicationBelongsToOtherOrg_ReturnsForbidden()
    {
        var otherOrgId = Guid.NewGuid();
        var otherJob = JobPosting.Create(otherOrgId, "Helper", "Warehouse", EngagementMode.FullTime, 1);
        var otherApp = CandidateApplication.Create(Guid.NewGuid(), otherJob.Id);
        typeof(CandidateApplication).GetProperty(nameof(CandidateApplication.JobPosting), BindingFlags.Public | BindingFlags.Instance)?
            .SetValue(otherApp, otherJob);
        _repository.Applications[otherApp.Id] = otherApp;

        var request = new ScheduleInterviewRequest(
            OrganisationId: _orgId,
            ApplicationId: otherApp.Id,
            ScheduledByUserAccountId: _userId,
            InterviewType: InterviewType.Phone,
            StartAt: DateTime.UtcNow.AddDays(1));

        var result = await _service.ScheduleInterviewAsync(request);

        Assert.False(result.Success);
        Assert.Equal(InterviewSchedulingErrorCodes.Forbidden, result.ErrorCode);
    }

    [Fact]
    public async Task ScheduleInterview_WhenApplicationNotFound_ReturnsNotFound()
    {
        var request = new ScheduleInterviewRequest(
            OrganisationId: _orgId,
            ApplicationId: Guid.NewGuid(),
            ScheduledByUserAccountId: _userId,
            InterviewType: InterviewType.Phone,
            StartAt: DateTime.UtcNow.AddDays(1));

        var result = await _service.ScheduleInterviewAsync(request);

        Assert.False(result.Success);
        Assert.Equal(InterviewSchedulingErrorCodes.NotFound, result.ErrorCode);
    }

    [Fact]
    public async Task ScheduleInterview_WithInvalidType_ReturnsValidationFailed()
    {
        var request = new ScheduleInterviewRequest(
            OrganisationId: _orgId,
            ApplicationId: _application.Id,
            ScheduledByUserAccountId: _userId,
            InterviewType: "INVALID_MODE",
            StartAt: DateTime.UtcNow.AddDays(1));

        var result = await _service.ScheduleInterviewAsync(request);

        Assert.False(result.Success);
        Assert.Equal(InterviewSchedulingErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task RescheduleInterview_HappyPath_UpdatesTimeAndStatus()
    {
        var start = DateTime.UtcNow.AddDays(2);
        var interview = Interview.Create(_application.Id, _orgId, _userId, InterviewType.Video, start);
        _repository.Interviews[interview.Id] = interview;

        var newStart = DateTime.UtcNow.AddDays(4);
        var request = new RescheduleInterviewRequest(
            OrganisationId: _orgId,
            InterviewId: interview.Id,
            CallerUserId: _userId,
            NewStartAt: newStart,
            LocationText: "New Room 102");

        var result = await _service.RescheduleInterviewAsync(request);

        Assert.True(result.Success);
        Assert.Equal(InterviewStatus.Rescheduled, result.Interview!.Status);
        Assert.Equal(newStart, result.Interview.ScheduledStartAt);
        Assert.Equal("New Room 102", result.Interview.LocationText);
    }

    [Fact]
    public async Task RescheduleInterview_FromDifferentOrg_ReturnsForbidden()
    {
        var interview = Interview.Create(_application.Id, _orgId, _userId, InterviewType.Video, DateTime.UtcNow.AddDays(2));
        _repository.Interviews[interview.Id] = interview;

        var otherOrgId = Guid.NewGuid();
        var request = new RescheduleInterviewRequest(
            OrganisationId: otherOrgId,
            InterviewId: interview.Id,
            CallerUserId: Guid.NewGuid(),
            NewStartAt: DateTime.UtcNow.AddDays(4));

        var result = await _service.RescheduleInterviewAsync(request);

        Assert.False(result.Success);
        Assert.Equal(InterviewSchedulingErrorCodes.Forbidden, result.ErrorCode);
    }

    [Fact]
    public async Task CancelInterview_HappyPath_CancelsInterview()
    {
        var interview = Interview.Create(_application.Id, _orgId, _userId, InterviewType.Phone, DateTime.UtcNow.AddDays(2));
        _repository.Interviews[interview.Id] = interview;

        var request = new CancelInterviewRequest(
            OrganisationId: _orgId,
            InterviewId: interview.Id,
            CallerUserId: _userId,
            Reason: "Candidate withdrew interest");

        var result = await _service.CancelInterviewAsync(request);

        Assert.True(result.Success);
        Assert.Equal(InterviewStatus.Cancelled, result.Interview!.Status);
        Assert.Contains("Candidate withdrew interest", result.Interview.Notes);
    }

    [Fact]
    public async Task CompleteInterview_HappyPath_CompletesWithOutcome()
    {
        var interview = Interview.Create(_application.Id, _orgId, _userId, InterviewType.Phone, DateTime.UtcNow.AddDays(2));
        _repository.Interviews[interview.Id] = interview;

        var request = new CompleteInterviewRequest(
            OrganisationId: _orgId,
            InterviewId: interview.Id,
            CallerUserId: _userId,
            Outcome: "PASSED",
            Notes: "Recommended for offer");

        var result = await _service.CompleteInterviewAsync(request);

        Assert.True(result.Success);
        Assert.Equal(InterviewStatus.Completed, result.Interview!.Status);
        Assert.Equal("PASSED", result.Interview.Outcome);
        Assert.Contains("Recommended for offer", result.Interview.Notes);
    }

    [Fact]
    public async Task GetInterviewsByApplication_ReturnsList()
    {
        var interview1 = Interview.Create(_application.Id, _orgId, _userId, InterviewType.Phone, DateTime.UtcNow.AddDays(1));
        var interview2 = Interview.Create(_application.Id, _orgId, _userId, InterviewType.Video, DateTime.UtcNow.AddDays(3));
        _repository.Interviews[interview1.Id] = interview1;
        _repository.Interviews[interview2.Id] = interview2;

        var result = await _service.GetInterviewsByApplicationAsync(_orgId, _application.Id, _userId);

        Assert.True(result.Success);
        Assert.Equal(2, result.Interviews.Count);
    }

    [Fact]
    public async Task GetInterviewById_HappyPath_ReturnsInterview()
    {
        var interview = Interview.Create(_application.Id, _orgId, _userId, InterviewType.Phone, DateTime.UtcNow.AddDays(1));
        _repository.Interviews[interview.Id] = interview;

        var result = await _service.GetInterviewByIdAsync(_orgId, interview.Id, _userId);

        Assert.True(result.Success);
        Assert.Equal(interview.Id, result.Interview!.Id);
    }
}
