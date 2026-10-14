using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E08.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E08;
using Xunit;

namespace IndiaWorks.Application.Tests.E08;

public sealed class JobContactPolicyServiceTests
{
    private sealed class InMemoryContactPolicyRepository : IJobContactPolicyRepository
    {
        public readonly Dictionary<Guid, JobPosting> Jobs = new();
        public readonly Dictionary<Guid, JobContactWindow> Windows = new();
        public readonly HashSet<(Guid CandidateId, Guid JobId)> Applications = new();
        public readonly List<CandidateContactEvent> RecordedEvents = new();
        public bool IsBlockedFlag { get; set; } = false;

        public Task<JobPosting?> GetJobPostingAsync(Guid jobPostingId, CancellationToken ct = default)
        {
            Jobs.TryGetValue(jobPostingId, out var job);
            return Task.FromResult(job);
        }

        public Task<JobContactWindow?> GetContactWindowAsync(Guid jobPostingId, CancellationToken ct = default)
        {
            Windows.TryGetValue(jobPostingId, out var window);
            return Task.FromResult(window);
        }

        public Task<bool> HasActiveApplicationAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken ct = default)
        {
            var hasApp = Applications.Contains((candidateProfileId, jobPostingId));
            return Task.FromResult(hasApp);
        }

        public Task<bool> IsCandidateOrEmployerBlockedAsync(Guid candidateProfileId, Guid organisationId, CancellationToken ct = default)
        {
            return Task.FromResult(IsBlockedFlag);
        }

        public Task RecordContactEventAsync(CandidateContactEvent contactEvent, CancellationToken ct = default)
        {
            RecordedEvents.Add(contactEvent);
            return Task.CompletedTask;
        }
    }

    private static JobPosting CreatePublishedJob(Guid jobId, Guid orgId)
    {
        var job = JobPosting.Create(orgId, "CNC Operator", "Experienced CNC operator needed", EngagementMode.FullTime, 1);
        // Transition: Draft -> Submitted -> Published
        job.Submit();
        job.Publish();
        return job;
    }

    [Fact]
    public async Task CheckAvailabilityAsync_EmptyCandidateOrJob_ReturnsValidationFailed()
    {
        var repo = new InMemoryContactPolicyRepository();
        var service = new JobContactPolicyService(repo);

        var r1 = await service.CheckAvailabilityAsync(new ContactAvailabilityRequest(Guid.Empty, Guid.NewGuid(), ContactChannel.Call));
        Assert.False(r1.IsAllowed);
        Assert.Equal(ContactPolicyErrorCodes.ValidationFailed, r1.ErrorCode);

        var r2 = await service.CheckAvailabilityAsync(new ContactAvailabilityRequest(Guid.NewGuid(), Guid.Empty, ContactChannel.Call));
        Assert.False(r2.IsAllowed);
        Assert.Equal(ContactPolicyErrorCodes.ValidationFailed, r2.ErrorCode);
    }

    [Fact]
    public async Task CheckAvailabilityAsync_CandidateOrEmployerBlocked_ReturnsContactBlocked()
    {
        var repo = new InMemoryContactPolicyRepository();
        var service = new JobContactPolicyService(repo);
        var candId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        var r1 = await service.CheckAvailabilityAsync(new ContactAvailabilityRequest(candId, jobId, ContactChannel.Call, IsCandidateBlocked: true));
        Assert.False(r1.IsAllowed);
        Assert.Equal(ContactPolicyErrorCodes.ContactBlocked, r1.ErrorCode);

        var r2 = await service.CheckAvailabilityAsync(new ContactAvailabilityRequest(candId, jobId, ContactChannel.Call, IsEmployerBlocked: true));
        Assert.False(r2.IsAllowed);
        Assert.Equal(ContactPolicyErrorCodes.ContactBlocked, r2.ErrorCode);
    }

    [Fact]
    public async Task CheckAvailabilityAsync_JobNotPublished_ReturnsJobNotOpen()
    {
        var repo = new InMemoryContactPolicyRepository();
        var service = new JobContactPolicyService(repo);
        var candId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        // Draft job only
        var draftJob = JobPosting.Create(Guid.NewGuid(), "Helper", "Workshop helper needed", EngagementMode.FullTime, 1);
        repo.Jobs[draftJob.Id] = draftJob;

        var result = await service.CheckAvailabilityAsync(new ContactAvailabilityRequest(candId, draftJob.Id, ContactChannel.Call));
        Assert.False(result.IsAllowed);
        Assert.Equal(ContactPolicyErrorCodes.JobNotOpen, result.ErrorCode);
    }

    [Fact]
    public async Task CheckAvailabilityAsync_ChannelDisabled_ReturnsChannelDisabled()
    {
        var repo = new InMemoryContactPolicyRepository();
        var service = new JobContactPolicyService(repo);
        var candId = Guid.NewGuid();
        var orgId = Guid.NewGuid();

        var job = CreatePublishedJob(Guid.NewGuid(), orgId);
        repo.Jobs[job.Id] = job;

        // Window allows only WhatsApp, call disabled
        var window = JobContactWindow.Create(
            job.Id,
            isCallAllowed: false,
            isWhatsappAllowed: true,
            isSmsAllowed: false);
        repo.Windows[job.Id] = window;

        var result = await service.CheckAvailabilityAsync(new ContactAvailabilityRequest(candId, job.Id, ContactChannel.Call));
        Assert.False(result.IsAllowed);
        Assert.Equal(ContactPolicyErrorCodes.ChannelDisabled, result.ErrorCode);
        Assert.Contains(ContactChannel.Whatsapp, result.AllowedChannels);
        Assert.DoesNotContain(ContactChannel.Call, result.AllowedChannels);
    }

    [Fact]
    public async Task CheckAvailabilityAsync_OutsideTimeWindow_ReturnsOutsideContactWindow()
    {
        var repo = new InMemoryContactPolicyRepository();
        var service = new JobContactPolicyService(repo);
        var candId = Guid.NewGuid();
        var orgId = Guid.NewGuid();

        var job = CreatePublishedJob(Guid.NewGuid(), orgId);
        repo.Jobs[job.Id] = job;

        // Window: 09:00 to 18:00
        var window = JobContactWindow.Create(
            job.Id,
            windowStartTime: new TimeOnly(9, 0),
            windowEndTime: new TimeOnly(18, 0),
            isCallAllowed: true,
            isWhatsappAllowed: true);
        repo.Windows[job.Id] = window;

        // Candidate attempts call at 20:30
        var result = await service.CheckAvailabilityAsync(new ContactAvailabilityRequest(
            candId,
            job.Id,
            ContactChannel.Call,
            CurrentTime: new TimeOnly(20, 30)));

        Assert.False(result.IsAllowed);
        Assert.Equal(ContactPolicyErrorCodes.OutsideContactWindow, result.ErrorCode);
    }

    [Fact]
    public async Task CheckAvailabilityAsync_InsideTimeWindow_ReturnsAllowed()
    {
        var repo = new InMemoryContactPolicyRepository();
        var service = new JobContactPolicyService(repo);
        var candId = Guid.NewGuid();
        var orgId = Guid.NewGuid();

        var job = CreatePublishedJob(Guid.NewGuid(), orgId);
        repo.Jobs[job.Id] = job;

        // Window: 10:00 to 17:00
        var window = JobContactWindow.Create(
            job.Id,
            windowStartTime: new TimeOnly(10, 0),
            windowEndTime: new TimeOnly(17, 0),
            isCallAllowed: true,
            isWhatsappAllowed: true);
        repo.Windows[job.Id] = window;

        // Candidate attempts WhatsApp at 14:15
        var result = await service.CheckAvailabilityAsync(new ContactAvailabilityRequest(
            candId,
            job.Id,
            ContactChannel.Whatsapp,
            CurrentTime: new TimeOnly(14, 15)));

        Assert.True(result.IsAllowed);
        Assert.Equal(ContactChannel.Whatsapp, result.RequestedChannel);
        Assert.Contains(ContactChannel.Call, result.AllowedChannels);
        Assert.Contains(ContactChannel.Whatsapp, result.AllowedChannels);
    }

    [Fact]
    public async Task RecordContactEventAsync_ValidPolicy_RecordsEventSuccessfully()
    {
        var repo = new InMemoryContactPolicyRepository();
        var policyService = new JobContactPolicyService(repo);
        var eventService = new CandidateContactEventService(repo, policyService);

        var candId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var job = CreatePublishedJob(Guid.NewGuid(), orgId);
        repo.Jobs[job.Id] = job;

        var window = JobContactWindow.Create(job.Id, isCallAllowed: true, isWhatsappAllowed: true);
        repo.Windows[job.Id] = window;

        var request = new RecordContactEventRequest(candId, job.Id, ContactChannel.Call, Outcome: "Initiated");
        var result = await eventService.RecordContactEventAsync(request);

        Assert.True(result.Success);
        Assert.NotNull(result.EventId);
        Assert.Single(repo.RecordedEvents);
        Assert.Equal(candId, repo.RecordedEvents[0].CandidateProfileId);
        Assert.Equal(job.Id, repo.RecordedEvents[0].JobPostingId);
        Assert.Equal(ContactChannel.Call, repo.RecordedEvents[0].Channel);
        Assert.Equal("Initiated", repo.RecordedEvents[0].Outcome);
    }

    [Fact]
    public async Task RecordContactEventAsync_PolicyDenied_FailsWithoutRecordingEvent()
    {
        var repo = new InMemoryContactPolicyRepository();
        var policyService = new JobContactPolicyService(repo);
        var eventService = new CandidateContactEventService(repo, policyService);

        var candId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var job = CreatePublishedJob(Guid.NewGuid(), orgId);
        repo.Jobs[job.Id] = job;

        // Call disabled
        var window = JobContactWindow.Create(job.Id, isCallAllowed: false, isWhatsappAllowed: true);
        repo.Windows[job.Id] = window;

        var request = new RecordContactEventRequest(candId, job.Id, ContactChannel.Call);
        var result = await eventService.RecordContactEventAsync(request);

        Assert.False(result.Success);
        Assert.Equal(ContactPolicyErrorCodes.ChannelDisabled, result.ErrorCode);
        Assert.Empty(repo.RecordedEvents);
    }
}
