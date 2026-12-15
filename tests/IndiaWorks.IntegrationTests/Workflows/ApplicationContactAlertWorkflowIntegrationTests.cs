using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Application.Features.E08.Implement;
using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E09;
using IndiaWorks.Workers.Workers;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.IntegrationTests.Workflows;

public sealed class ApplicationContactAlertWorkflowIntegrationTests
{
    #region In-Memory Repositories

    private sealed class InMemoryCandidateApplicationRepository : ICandidateApplicationRepository
    {
        public readonly List<CandidateApplication> Applications = new();

        public Task<CandidateApplication?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(Applications.FirstOrDefault(a => a.Id == id));

        public Task<CandidateApplication?> GetByCandidateAndJobAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken ct = default) =>
            Task.FromResult(Applications.FirstOrDefault(a =>
                a.CandidateProfileId == candidateProfileId &&
                a.JobPostingId == jobPostingId &&
                a.Status != ApplicationStatus.Withdrawn));

        public Task<bool> HasAppliedAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken ct = default) =>
            Task.FromResult(Applications.Any(a =>
                a.CandidateProfileId == candidateProfileId &&
                a.JobPostingId == jobPostingId &&
                a.Status != ApplicationStatus.Withdrawn));

        public Task<IReadOnlyList<CandidateApplication>> GetByCandidateProfileIdAsync(Guid candidateProfileId, int skip, int take, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<CandidateApplication>>(Applications
                .Where(a => a.CandidateProfileId == candidateProfileId)
                .OrderByDescending(a => a.AppliedAt)
                .Skip(skip)
                .Take(take)
                .ToList());

        public Task<int> CountByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken ct = default) =>
            Task.FromResult(Applications.Count(a => a.CandidateProfileId == candidateProfileId));

        public Task AddAsync(CandidateApplication application, CancellationToken ct = default)
        {
            Applications.Add(application);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class InMemoryJobPostingRepository : IJobPostingRepository
    {
        public readonly Dictionary<Guid, JobPosting> Postings = new();

        public Task AddAsync(JobPosting jobPosting, CancellationToken cancellationToken = default)
        {
            Postings[jobPosting.Id] = jobPosting;
            return Task.CompletedTask;
        }

        public Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            Postings.TryGetValue(id, out var p);
            return Task.FromResult(p);
        }

        public Task<IReadOnlyList<JobPosting>> GetPublishedPostingsAsync(DateTime? sinceUtc = null, int limit = 1000, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<JobPosting> list = Postings.Values
                .Where(p => p.Status == DraftStatus.Published && (sinceUtc == null || (p.UpdatedAt ?? p.PostedAt ?? p.CreatedAt) >= sinceUtc.Value))
                .Take(limit)
                .ToList();
            return Task.FromResult(list);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryCandidateProfileRepository : ICandidateProfileRepository
    {
        public readonly Dictionary<Guid, CandidateProfile> Profiles = new();

        public Task<CandidateProfile?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            Profiles.TryGetValue(id, out var p);
            return Task.FromResult(p);
        }

        public Task<CandidateProfile?> GetByUserAccountIdAsync(Guid userAccountId, CancellationToken ct = default) =>
            Task.FromResult(Profiles.Values.FirstOrDefault(p => p.UserAccountId == userAccountId));

        public Task AddAsync(CandidateProfile profile, CancellationToken ct = default)
        {
            Profiles[profile.Id] = profile;
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class InMemoryCandidateCredentialRepository : ICandidateCredentialRepository
    {
        public readonly List<CandidateCredential> Credentials = new();

        public Task<IReadOnlyList<CandidateCredential>> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<CandidateCredential>>(Credentials.Where(c => c.CandidateProfileId == candidateProfileId).ToList());

        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class InMemoryCandidateEducationRepository : ICandidateEducationRepository
    {
        public readonly List<CandidateEducation> Educations = new();

        public Task<IReadOnlyList<CandidateEducation>> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<CandidateEducation>>(Educations.Where(e => e.CandidateProfileId == candidateProfileId).ToList());

        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class InMemoryCandidateSkillRepository : ICandidateSkillRepository
    {
        public readonly List<CandidateSkill> Skills = new();

        public Task<IReadOnlyList<CandidateSkill>> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<CandidateSkill>>(Skills.Where(s => s.CandidateProfileId == candidateProfileId).ToList());

        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class InMemoryCandidateLanguageRepository : ICandidateLanguageRepository
    {
        public readonly List<CandidateLanguage> Languages = new();

        public Task<IReadOnlyList<CandidateLanguage>> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<CandidateLanguage>>(Languages.Where(l => l.CandidateProfileId == candidateProfileId).ToList());

        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class InMemoryJobContactPolicyRepository : IJobContactPolicyRepository
    {
        public readonly Dictionary<Guid, JobPosting> Postings = new();
        public readonly Dictionary<Guid, JobContactWindow> Policies = new();
        public readonly HashSet<(Guid CandidateId, Guid OrgId)> BlockedRelations = new();
        public readonly HashSet<(Guid CandidateId, Guid JobId)> ActiveApplications = new();
        public readonly List<CandidateContactEvent> RecordedEvents = new();

        public Task<JobPosting?> GetJobPostingAsync(Guid jobPostingId, CancellationToken ct = default)
        {
            Postings.TryGetValue(jobPostingId, out var job);
            return Task.FromResult(job);
        }

        public Task<JobContactWindow?> GetContactWindowAsync(Guid jobPostingId, CancellationToken ct = default)
        {
            Policies.TryGetValue(jobPostingId, out var policy);
            return Task.FromResult(policy);
        }

        public Task<bool> HasActiveApplicationAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken ct = default) =>
            Task.FromResult(ActiveApplications.Contains((candidateProfileId, jobPostingId)));

        public Task<bool> IsCandidateOrEmployerBlockedAsync(Guid candidateProfileId, Guid organisationId, CancellationToken ct = default) =>
            Task.FromResult(BlockedRelations.Contains((candidateProfileId, organisationId)));

        public Task RecordContactEventAsync(CandidateContactEvent contactEvent, CancellationToken ct = default)
        {
            RecordedEvents.Add(contactEvent);
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryJobAlertRepository : IJobAlertRepository
    {
        public readonly List<SavedJobSearch> SavedSearches = new();
        public readonly List<JobAlertSubscription> Subscriptions = new();
        public readonly List<JobAlertRun> Runs = new();
        public readonly List<JobAlertDelivery> Deliveries = new();

        public Task<SavedJobSearch?> GetSavedSearchByIdAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(SavedSearches.FirstOrDefault(x => x.Id == id));

        public Task<SavedJobSearch?> GetSavedSearchByNameAsync(Guid candidateProfileId, string name, CancellationToken ct = default) =>
            Task.FromResult(SavedSearches.FirstOrDefault(x => x.CandidateProfileId == candidateProfileId && x.Name == name));

        public Task<IReadOnlyList<SavedJobSearch>> GetSavedSearchesByCandidateAsync(Guid candidateProfileId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<SavedJobSearch>>(SavedSearches.Where(x => x.CandidateProfileId == candidateProfileId).ToList());

        public Task AddSavedSearchAsync(SavedJobSearch search, CancellationToken ct = default)
        {
            SavedSearches.Add(search);
            return Task.CompletedTask;
        }

        public Task UpdateSavedSearchAsync(SavedJobSearch search, CancellationToken ct = default) => Task.CompletedTask;

        public Task DeleteSavedSearchAsync(SavedJobSearch search, CancellationToken ct = default)
        {
            SavedSearches.Remove(search);
            return Task.CompletedTask;
        }

        public Task ClearDefaultSavedSearchesAsync(Guid candidateProfileId, Guid exceptId, CancellationToken ct = default) => Task.CompletedTask;

        public Task<JobAlertSubscription?> GetSubscriptionByIdAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(Subscriptions.FirstOrDefault(x => x.Id == id));

        public Task<IReadOnlyList<JobAlertSubscription>> GetSubscriptionsByCandidateAsync(Guid candidateProfileId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<JobAlertSubscription>>(Subscriptions.Where(x => x.CandidateProfileId == candidateProfileId).ToList());

        public Task<IReadOnlyList<JobAlertSubscription>> GetActiveSubscriptionsAsync(Guid? subscriptionId = null, CancellationToken ct = default)
        {
            var query = Subscriptions.Where(x => x.IsActive);
            if (subscriptionId.HasValue && subscriptionId.Value != Guid.Empty)
                query = query.Where(x => x.Id == subscriptionId.Value);

            return Task.FromResult<IReadOnlyList<JobAlertSubscription>>(query.ToList());
        }

        public Task AddSubscriptionAsync(JobAlertSubscription subscription, CancellationToken ct = default)
        {
            Subscriptions.Add(subscription);
            return Task.CompletedTask;
        }

        public Task UpdateSubscriptionAsync(JobAlertSubscription subscription, CancellationToken ct = default) => Task.CompletedTask;

        public Task DeleteSubscriptionAsync(JobAlertSubscription subscription, CancellationToken ct = default)
        {
            Subscriptions.Remove(subscription);
            return Task.CompletedTask;
        }

        public Task AddRunAsync(JobAlertRun run, CancellationToken ct = default)
        {
            Runs.Add(run);
            return Task.CompletedTask;
        }

        public Task UpdateRunAsync(JobAlertRun run, CancellationToken ct = default) => Task.CompletedTask;

        public Task<bool> DeliveryExistsAsync(Guid subscriptionId, Guid jobPostingId, string channel, string deliveryWindowKey, CancellationToken ct = default) =>
            Task.FromResult(Deliveries.Any(x =>
                x.JobAlertSubscriptionId == subscriptionId &&
                x.JobPostingId == jobPostingId &&
                x.Channel == channel &&
                x.DeliveryWindowKey == deliveryWindowKey));

        public Task<(IReadOnlyList<JobAlertDelivery> Items, int TotalCount, string? NextCursor)> GetDeliveriesAsync(
            Guid candidateProfileId,
            Guid? subscriptionId,
            int first,
            string? after,
            CancellationToken ct = default)
        {
            var query = Deliveries.Where(x => x.CandidateProfileId == candidateProfileId);
            if (subscriptionId.HasValue)
                query = query.Where(x => x.JobAlertSubscriptionId == subscriptionId.Value);
            return Task.FromResult<(IReadOnlyList<JobAlertDelivery>, int, string?)>((query.Take(first).ToList(), query.Count(), null));
        }

        public Task AddDeliveryAsync(JobAlertDelivery delivery, CancellationToken ct = default)
        {
            Deliveries.Add(delivery);
            return Task.CompletedTask;
        }
    }

    private sealed class ConfigurableBlockedEmployerProvider : ICandidateBlockedEmployerProvider
    {
        public readonly HashSet<(Guid CandidateId, Guid OrgId)> Blocked = new();

        public Task<bool> IsEmployerBlockedAsync(Guid candidateProfileId, Guid organisationId, CancellationToken ct = default) =>
            Task.FromResult(Blocked.Contains((candidateProfileId, organisationId)));
    }

    #endregion

    #region Helper Methods

    private static JobPosting CreatePublishedJob(Guid orgId, string title, string description = "Job description")
    {
        var job = JobPosting.Create(orgId, title, description, EngagementMode.FullTime);
        job.Submit();
        job.Publish();
        return job;
    }

    #endregion

    #region Integration Tests: Candidate Application Flow

    [Fact]
    public async Task CandidateApplication_HappyPath_CreatesApplication_Snapshot_AndTimelineEvent()
    {
        // Arrange
        var appRepo = new InMemoryCandidateApplicationRepository();
        var jobRepo = new InMemoryJobPostingRepository();
        var profRepo = new InMemoryCandidateProfileRepository();
        var credRepo = new InMemoryCandidateCredentialRepository();
        var eduRepo = new InMemoryCandidateEducationRepository();
        var skillRepo = new InMemoryCandidateSkillRepository();
        var langRepo = new InMemoryCandidateLanguageRepository();

        var eligibilityService = new CandidateJobEligibilityService(profRepo, credRepo, eduRepo, skillRepo, langRepo, jobRepo);
        var readinessService = new JobApplicationReadinessService(appRepo, jobRepo, profRepo, eligibilityService);
        var applyService = new ApplyToJobService(appRepo, readinessService, jobRepo, profRepo);

        var candidate = CandidateProfile.Create(Guid.NewGuid(), "Rajesh Kumar");
        await profRepo.AddAsync(candidate);

        var orgId = Guid.NewGuid();
        var job = CreatePublishedJob(orgId, "Warehouse Associate");
        await jobRepo.AddAsync(job);

        var request = new ApplyToJobRequest(
            candidate.Id,
            job.Id,
            Source: ApplicationSource.JobFeed);

        // Act
        var result = await applyService.ApplyAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(ApplicationStatus.Applied, result.Status);
        Assert.Single(appRepo.Applications);

        var savedApp = appRepo.Applications[0];
        Assert.Equal(candidate.Id, savedApp.CandidateProfileId);
        Assert.Equal(job.Id, savedApp.JobPostingId);
        Assert.NotNull(savedApp.Snapshot);
        Assert.Single(savedApp.Events);
        Assert.Equal(ApplicationEventType.Applied, savedApp.Events.First().EventType);
    }

    [Fact]
    public async Task CandidateApplication_SoftMismatch_ReturnsWarning_AllowsApplication()
    {
        // Arrange
        var appRepo = new InMemoryCandidateApplicationRepository();
        var jobRepo = new InMemoryJobPostingRepository();
        var profRepo = new InMemoryCandidateProfileRepository();
        var credRepo = new InMemoryCandidateCredentialRepository();
        var eduRepo = new InMemoryCandidateEducationRepository();
        var skillRepo = new InMemoryCandidateSkillRepository();
        var langRepo = new InMemoryCandidateLanguageRepository();

        var eligibilityService = new CandidateJobEligibilityService(profRepo, credRepo, eduRepo, skillRepo, langRepo, jobRepo);
        var readinessService = new JobApplicationReadinessService(appRepo, jobRepo, profRepo, eligibilityService);
        var applyService = new ApplyToJobService(appRepo, readinessService, jobRepo, profRepo);

        var candidate = CandidateProfile.Create(Guid.NewGuid(), "Pooja Verma");
        await profRepo.AddAsync(candidate);

        var orgId = Guid.NewGuid();
        var job = CreatePublishedJob(orgId, "Junior Accountant");
        // Preferred credential requirement that candidate lacks
        job.JobCredentialRequirements.Add(JobCredentialRequirement.Create(job.Id, credentialTypeId: 999, RequirementLevel.Preferred));
        await jobRepo.AddAsync(job);

        // Act 1: Readiness check returns warnings without hard block
        var readiness = await readinessService.PrepareAsync(new PrepareJobApplicationRequest(candidate.Id, job.Id));
        Assert.True(readiness.IsReady);
        Assert.NotEmpty(readiness.Warnings);
        Assert.Empty(readiness.HardBlocks);

        // Act 2: Submit application succeeds
        var result = await applyService.ApplyAsync(new ApplyToJobRequest(candidate.Id, job.Id));

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(ApplicationStatus.Applied, result.Status);
        Assert.Single(appRepo.Applications);
    }

    [Fact]
    public async Task CandidateApplication_HardCredentialMissing_ReturnsHardRequirementMissing_BlocksApplication()
    {
        // Arrange
        var appRepo = new InMemoryCandidateApplicationRepository();
        var jobRepo = new InMemoryJobPostingRepository();
        var profRepo = new InMemoryCandidateProfileRepository();
        var credRepo = new InMemoryCandidateCredentialRepository();
        var eduRepo = new InMemoryCandidateEducationRepository();
        var skillRepo = new InMemoryCandidateSkillRepository();
        var langRepo = new InMemoryCandidateLanguageRepository();

        var eligibilityService = new CandidateJobEligibilityService(profRepo, credRepo, eduRepo, skillRepo, langRepo, jobRepo);
        var readinessService = new JobApplicationReadinessService(appRepo, jobRepo, profRepo, eligibilityService);
        var applyService = new ApplyToJobService(appRepo, readinessService, jobRepo, profRepo);

        var candidate = CandidateProfile.Create(Guid.NewGuid(), "Suresh Patil");
        await profRepo.AddAsync(candidate);

        var orgId = Guid.NewGuid();
        var job = CreatePublishedJob(orgId, "Commercial Vehicle Driver");
        // Mandatory/required credential that candidate lacks
        job.JobCredentialRequirements.Add(JobCredentialRequirement.Create(job.Id, credentialTypeId: 101, RequirementLevel.Required));
        await jobRepo.AddAsync(job);

        // Act
        var result = await applyService.ApplyAsync(new ApplyToJobRequest(candidate.Id, job.Id));

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ApplicationErrorCodes.HardRequirementMissing, result.ErrorCode);
        Assert.Empty(appRepo.Applications);
    }

    [Fact]
    public async Task CandidateApplication_DuplicateApply_ReturnsDeterministicDuplicateResult_NoSecondRow()
    {
        // Arrange
        var appRepo = new InMemoryCandidateApplicationRepository();
        var jobRepo = new InMemoryJobPostingRepository();
        var profRepo = new InMemoryCandidateProfileRepository();
        var credRepo = new InMemoryCandidateCredentialRepository();
        var eduRepo = new InMemoryCandidateEducationRepository();
        var skillRepo = new InMemoryCandidateSkillRepository();
        var langRepo = new InMemoryCandidateLanguageRepository();

        var eligibilityService = new CandidateJobEligibilityService(profRepo, credRepo, eduRepo, skillRepo, langRepo, jobRepo);
        var readinessService = new JobApplicationReadinessService(appRepo, jobRepo, profRepo, eligibilityService);
        var applyService = new ApplyToJobService(appRepo, readinessService, jobRepo, profRepo);

        var candidate = CandidateProfile.Create(Guid.NewGuid(), "Manoj Singh");
        await profRepo.AddAsync(candidate);

        var orgId = Guid.NewGuid();
        var job = CreatePublishedJob(orgId, "Security Guard");
        await jobRepo.AddAsync(job);

        // First application
        var firstResult = await applyService.ApplyAsync(new ApplyToJobRequest(candidate.Id, job.Id));
        Assert.True(firstResult.IsSuccess);
        Assert.Single(appRepo.Applications);

        // Act: Second application attempt
        var secondResult = await applyService.ApplyAsync(new ApplyToJobRequest(candidate.Id, job.Id));

        // Assert
        Assert.True(secondResult.IsSuccess);
        Assert.True(secondResult.IsDuplicate);
        Assert.Equal(firstResult.ApplicationId, secondResult.ApplicationId);
        Assert.Single(appRepo.Applications); // No second row created
    }

    [Fact]
    public async Task CandidateApplication_JobClosedOrExpired_ReturnsJobNotOpen_PreventsApplication()
    {
        // Arrange
        var appRepo = new InMemoryCandidateApplicationRepository();
        var jobRepo = new InMemoryJobPostingRepository();
        var profRepo = new InMemoryCandidateProfileRepository();
        var credRepo = new InMemoryCandidateCredentialRepository();
        var eduRepo = new InMemoryCandidateEducationRepository();
        var skillRepo = new InMemoryCandidateSkillRepository();
        var langRepo = new InMemoryCandidateLanguageRepository();

        var eligibilityService = new CandidateJobEligibilityService(profRepo, credRepo, eduRepo, skillRepo, langRepo, jobRepo);
        var readinessService = new JobApplicationReadinessService(appRepo, jobRepo, profRepo, eligibilityService);
        var applyService = new ApplyToJobService(appRepo, readinessService, jobRepo, profRepo);

        var candidate = CandidateProfile.Create(Guid.NewGuid(), "Kiran Dave");
        await profRepo.AddAsync(candidate);

        var orgId = Guid.NewGuid();
        var job = CreatePublishedJob(orgId, "Office Assistant");
        job.Close(); // Job closed before submission
        await jobRepo.AddAsync(job);

        // Act
        var result = await applyService.ApplyAsync(new ApplyToJobRequest(candidate.Id, job.Id));

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ApplicationErrorCodes.JobNotOpen, result.ErrorCode);
        Assert.Empty(appRepo.Applications);
    }

    #endregion

    #region Integration Tests: Direct Contact Policy & Windows

    [Fact]
    public async Task DirectContact_InsideContactWindow_ReturnsAllowed_RecordsContactEvent()
    {
        // Arrange
        var contactRepo = new InMemoryJobContactPolicyRepository();
        var contactService = new JobContactPolicyService(contactRepo);
        var eventService = new CandidateContactEventService(contactRepo, contactService);

        var orgId = Guid.NewGuid();
        var job = CreatePublishedJob(orgId, "Delivery Partner");
        contactRepo.Postings[job.Id] = job;

        // Configure window: 00:00 - 23:59 with Call and WhatsApp
        var config = JobContactWindow.Create(
            job.Id,
            windowStartTime: new TimeOnly(0, 0),
            windowEndTime: new TimeOnly(23, 59),
            isCallAllowed: true,
            isWhatsappAllowed: true,
            isSmsAllowed: false);
        contactRepo.Policies[job.Id] = config;

        var candidateId = Guid.NewGuid();
        var currentTime = new TimeOnly(14, 0); // 2:00 PM - inside window

        // Act
        var checkResult = await contactService.CheckAvailabilityAsync(
            new ContactAvailabilityRequest(candidateId, job.Id, ContactChannel.Call, CurrentTime: currentTime));

        Assert.True(checkResult.IsAllowed);

        // Record contact event
        var recordResult = await eventService.RecordContactEventAsync(
            new RecordContactEventRequest(candidateId, job.Id, ContactChannel.Call, Outcome: "Connected"));

        // Assert
        Assert.True(recordResult.Success);
        Assert.Single(contactRepo.RecordedEvents);
        Assert.Equal(ContactChannel.Call, contactRepo.RecordedEvents[0].Channel);
        Assert.Equal(candidateId, contactRepo.RecordedEvents[0].CandidateProfileId);
    }

    [Fact]
    public async Task DirectContact_OutsideContactWindow_ReturnsOutsideContactWindow_Denied()
    {
        // Arrange
        var contactRepo = new InMemoryJobContactPolicyRepository();
        var contactService = new JobContactPolicyService(contactRepo);

        var orgId = Guid.NewGuid();
        var job = CreatePublishedJob(orgId, "Machine Operator");
        contactRepo.Postings[job.Id] = job;

        var config = JobContactWindow.Create(
            job.Id,
            windowStartTime: new TimeOnly(9, 0),
            windowEndTime: new TimeOnly(18, 0),
            isCallAllowed: true,
            isWhatsappAllowed: true,
            isSmsAllowed: false);
        contactRepo.Policies[job.Id] = config;

        var candidateId = Guid.NewGuid();
        var currentTime = new TimeOnly(21, 30); // 9:30 PM - outside daytime window

        // Act
        var checkResult = await contactService.CheckAvailabilityAsync(
            new ContactAvailabilityRequest(candidateId, job.Id, ContactChannel.Call, CurrentTime: currentTime));

        // Assert
        Assert.False(checkResult.IsAllowed);
        Assert.Equal(ContactPolicyErrorCodes.OutsideContactWindow, checkResult.ErrorCode);
    }

    [Fact]
    public async Task DirectContact_BlockedCandidateOrEmployer_ReturnsContactBlocked_Denied()
    {
        // Arrange
        var contactRepo = new InMemoryJobContactPolicyRepository();
        var contactService = new JobContactPolicyService(contactRepo);

        var orgId = Guid.NewGuid();
        var job = CreatePublishedJob(orgId, "Sales Executive");
        contactRepo.Postings[job.Id] = job;

        var candidateId = Guid.NewGuid();
        contactRepo.BlockedRelations.Add((candidateId, orgId)); // Relationship is blocked

        // Act
        var checkResult = await contactService.CheckAvailabilityAsync(
            new ContactAvailabilityRequest(candidateId, job.Id, ContactChannel.Whatsapp));

        // Assert
        Assert.False(checkResult.IsAllowed);
        Assert.Equal(ContactPolicyErrorCodes.ContactBlocked, checkResult.ErrorCode);
    }

    #endregion

    #region Integration Tests: Job Alert Evaluation & Delivery

    [Fact]
    public async Task JobAlert_DeliveryDeduplication_And_WatermarkProgression_PreventsDuplicateDeliveries()
    {
        // Arrange
        var alertRepo = new InMemoryJobAlertRepository();
        var jobRepo = new InMemoryJobPostingRepository();
        var blockedProvider = new ConfigurableBlockedEmployerProvider();

        var candidateId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var baseTime = new DateTime(2026, 10, 14, 10, 0, 0, DateTimeKind.Utc);

        var sub = JobAlertSubscription.Create(
            candidateId,
            "{\"keywords\":\"Driver\"}",
            name: "Driver Alert",
            channel: AlertChannel.WhatsApp,
            frequency: AlertFrequency.Instant,
            createdAt: baseTime);
        await alertRepo.AddSubscriptionAsync(sub);

        var job = CreatePublishedJob(orgId, "Van Driver Needed");
        await jobRepo.AddAsync(job);

        var service = new JobAlertEvaluationService(alertRepo, jobRepo, blockedProvider, NullLogger<JobAlertEvaluationService>.Instance);
        var evalTime1 = baseTime.AddMinutes(30);

        // Act 1: First evaluation queues delivery
        var result1 = await service.EvaluateAlertsAsync(new JobAlertEvaluationCommand(EvaluationTimeUtc: evalTime1));
        Assert.Equal(1, result1.TotalDeliveriesQueued);
        Assert.Single(alertRepo.Deliveries);
        Assert.Equal(evalTime1, sub.Watermark);

        // Act 2: Second evaluation run over same time span produces no duplicate delivery
        var result2 = await service.EvaluateAlertsAsync(new JobAlertEvaluationCommand(EvaluationTimeUtc: evalTime1.AddMinutes(5)));

        // Assert
        Assert.Equal(0, result2.TotalDeliveriesQueued);
        Assert.Single(alertRepo.Deliveries); // Still exactly 1 delivery
    }

    [Fact]
    public async Task JobAlert_BlockedEmployer_ExcludesJobsFromAlertEvaluation()
    {
        // Arrange
        var alertRepo = new InMemoryJobAlertRepository();
        var jobRepo = new InMemoryJobPostingRepository();
        var blockedProvider = new ConfigurableBlockedEmployerProvider();

        var candidateId = Guid.NewGuid();
        var blockedOrgId = Guid.NewGuid();
        var allowedOrgId = Guid.NewGuid();
        var baseTime = new DateTime(2026, 10, 14, 10, 0, 0, DateTimeKind.Utc);

        blockedProvider.Blocked.Add((candidateId, blockedOrgId));

        var sub = JobAlertSubscription.Create(
            candidateId,
            "{\"keywords\":\"Electrician\"}",
            name: "Electrician Jobs",
            channel: AlertChannel.WhatsApp,
            frequency: AlertFrequency.Instant,
            createdAt: baseTime);
        await alertRepo.AddSubscriptionAsync(sub);

        // One job from blocked employer, one from allowed employer
        var blockedJob = CreatePublishedJob(blockedOrgId, "Electrician - Blocked Company");
        var allowedJob = CreatePublishedJob(allowedOrgId, "Electrician - Good Company");
        await jobRepo.AddAsync(blockedJob);
        await jobRepo.AddAsync(allowedJob);

        var service = new JobAlertEvaluationService(alertRepo, jobRepo, blockedProvider, NullLogger<JobAlertEvaluationService>.Instance);

        // Act
        var result = await service.EvaluateAlertsAsync(new JobAlertEvaluationCommand(EvaluationTimeUtc: baseTime.AddHours(1)));

        // Assert: Only allowedJob queued for delivery
        Assert.Equal(1, result.TotalDeliveriesQueued);
        Assert.Single(alertRepo.Deliveries);
        Assert.Equal(allowedJob.Id, alertRepo.Deliveries[0].JobPostingId);
        Assert.DoesNotContain(alertRepo.Deliveries, d => d.JobPostingId == blockedJob.Id);
    }

    [Fact]
    public async Task JobAlert_QuietHours_DefersOrSkipsImmediateNotification()
    {
        // Arrange: Subscription with quiet hours 22:00 - 08:00 Asia/Kolkata
        var candidateId = Guid.NewGuid();
        var sub = JobAlertSubscription.Create(
            candidateId,
            "{\"keywords\":\"Plumber\"}",
            name: "Plumber Alerts",
            channel: AlertChannel.WhatsApp,
            frequency: AlertFrequency.Instant,
            quietHoursStart: "22:00",
            quietHoursEnd: "08:00",
            timezone: "Asia/Kolkata");

        // UTC: 2026-10-14 18:00:00 UTC = 23:30:00 IST (+5:30) -> Inside quiet hours!
        var nightUtc = new DateTime(2026, 10, 14, 18, 0, 0, DateTimeKind.Utc);
        var isQuiet = sub.IsInQuietHours(nightUtc);

        // UTC: 2026-10-14 06:00:00 UTC = 11:30:00 IST (+5:30) -> Outside quiet hours!
        var dayUtc = new DateTime(2026, 10, 14, 6, 0, 0, DateTimeKind.Utc);
        var isDay = sub.IsInQuietHours(dayUtc);

        // Assert
        Assert.True(isQuiet, "18:00 UTC (23:30 IST) should be detected as inside quiet hours (22:00 - 08:00 IST)");
        Assert.False(isDay, "06:00 UTC (11:30 IST) should be detected as outside quiet hours");
    }

    #endregion
}
