using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Application.Features.E08.Implement;
using IndiaWorks.Application.Features.E10.Synchronize;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E10;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E10;

public sealed class SynchronizeTests
{
    private sealed class InMemorySyncRepository : IApplicationCrmSynchronizationRepository
    {
        public readonly Dictionary<Guid, CandidateApplication> Applications = new();
        public readonly Dictionary<(Guid OrgId, Guid CandidateId), EmployerCandidateRelationship> Relationships = new();
        public readonly HashSet<(Guid OrgId, Guid UserId)> Memberships = new();

        public Task<CandidateApplication?> GetApplicationWithEventsAndJobAsync(Guid applicationId, CancellationToken ct = default)
        {
            Applications.TryGetValue(applicationId, out var app);
            return Task.FromResult(app);
        }

        public Task<EmployerCandidateRelationship?> GetRelationshipAsync(Guid organisationId, Guid candidateProfileId, CancellationToken ct = default)
        {
            Relationships.TryGetValue((organisationId, candidateProfileId), out var rel);
            return Task.FromResult(rel);
        }

        public Task<bool> IsUserOrganisationMemberAsync(Guid organisationId, Guid userAccountId, CancellationToken ct = default)
        {
            return Task.FromResult(Memberships.Contains((organisationId, userAccountId)));
        }

        public Task AddRelationshipAsync(EmployerCandidateRelationship relationship, CancellationToken ct = default)
        {
            Relationships[(relationship.OrganisationId, relationship.CandidateProfileId)] = relationship;
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken ct = default)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryApplicationRepository : ICandidateApplicationRepository
    {
        public readonly Dictionary<Guid, CandidateApplication> Applications = new();

        public Task<CandidateApplication?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            Applications.TryGetValue(id, out var app);
            return Task.FromResult(app);
        }

        public Task<CandidateApplication?> GetByCandidateAndJobAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken ct = default)
        {
            var app = Applications.Values.FirstOrDefault(a => a.CandidateProfileId == candidateProfileId && a.JobPostingId == jobPostingId);
            return Task.FromResult(app);
        }

        public Task<bool> HasAppliedAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken ct = default)
        {
            var exists = Applications.Values.Any(a => a.CandidateProfileId == candidateProfileId && a.JobPostingId == jobPostingId);
            return Task.FromResult(exists);
        }

        public Task<IReadOnlyList<CandidateApplication>> GetByCandidateProfileIdAsync(Guid candidateProfileId, int skip, int take, CancellationToken ct = default)
        {
            var list = Applications.Values
                .Where(a => a.CandidateProfileId == candidateProfileId)
                .Skip(skip)
                .Take(take)
                .ToList();
            return Task.FromResult<IReadOnlyList<CandidateApplication>>(list);
        }

        public Task<int> CountByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken ct = default)
        {
            var count = Applications.Values.Count(a => a.CandidateProfileId == candidateProfileId);
            return Task.FromResult(count);
        }

        public Task AddAsync(CandidateApplication application, CancellationToken ct = default)
        {
            Applications[application.Id] = application;
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken ct = default)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryJobPostingRepository : IJobPostingRepository
    {
        public readonly Dictionary<Guid, JobPosting> Jobs = new();

        public Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            Jobs.TryGetValue(id, out var job);
            return Task.FromResult(job);
        }

        public Task AddAsync(JobPosting job, CancellationToken ct = default)
        {
            Jobs[job.Id] = job;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(JobPosting job, CancellationToken ct = default)
        {
            Jobs[job.Id] = job;
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken ct = default)
        {
            return Task.CompletedTask;
        }
    }

    private sealed class InMemoryCandidateProfileRepository : ICandidateProfileRepository
    {
        public readonly Dictionary<Guid, CandidateProfile> Profiles = new();

        public Task<CandidateProfile?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            Profiles.TryGetValue(id, out var profile);
            return Task.FromResult(profile);
        }

        public Task AddAsync(CandidateProfile profile, CancellationToken ct = default)
        {
            Profiles[profile.Id] = profile;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(CandidateProfile profile, CancellationToken ct = default)
        {
            Profiles[profile.Id] = profile;
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken ct = default)
        {
            return Task.CompletedTask;
        }
    }

    private static (CandidateApplication App, JobPosting Job) CreateTestApplication(Guid orgId)
    {
        var candidateId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        var jobCtor = typeof(JobPosting)
            .GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance)
            .First();
        var job = (JobPosting)jobCtor.Invoke(null);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Id))!.SetValue(job, jobId);
        typeof(JobPosting).GetProperty(nameof(JobPosting.OrganisationId))!.SetValue(job, orgId);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Status))!.SetValue(job, DraftStatus.Published);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Title))!.SetValue(job, "Site Supervisor");

        var app = CandidateApplication.Create(candidateId, jobId, ApplicationSource.Direct);
        typeof(CandidateApplication).GetProperty(nameof(CandidateApplication.JobPosting))!.SetValue(app, job);

        return (app, job);
    }

    [Fact]
    public async Task SynchronizeActions_ShortlistContactInterviewOfferHire_AppendsEventsWithoutLosingHistory()
    {
        var repo = new InMemorySyncRepository();
        var service = new ApplicationCrmSynchronizationService(repo, NullLogger<ApplicationCrmSynchronizationService>.Instance);

        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        repo.Memberships.Add((orgId, userId));

        var (app, _) = CreateTestApplication(orgId);
        repo.Applications[app.Id] = app;

        // 1. Initial application already has Applied event (1 event)
        Assert.Single(app.Events);
        Assert.Equal(ApplicationEventType.Applied, app.Events.First().EventType);

        // 2. Shortlist
        var shortlistResult = await service.ShortlistAsync(new SynchronizeShortlistRequest(orgId, app.Id, userId, "Strong background"));
        Assert.True(shortlistResult.Success);
        Assert.Equal(ApplicationStatus.Shortlisted, app.Status);
        Assert.Equal(RelationshipStage.Screening, shortlistResult.RelationshipStage);
        Assert.Equal(2, app.Events.Count);

        // 3. Contact
        var contactResult = await service.RecordContactAsync(new SynchronizeContactRequest(orgId, app.Id, userId, "WHATSAPP", "Discussed relocation"));
        Assert.True(contactResult.Success);
        Assert.Equal(RelationshipStage.Contacted, contactResult.RelationshipStage);
        Assert.Equal(3, app.Events.Count);

        // 4. Interview Scheduled
        var interviewId = Guid.NewGuid();
        var interviewResult = await service.RecordInterviewScheduledAsync(new SynchronizeInterviewRequest(orgId, app.Id, userId, interviewId, "VIDEO", DateTime.UtcNow.AddDays(2), "Technical"));
        Assert.True(interviewResult.Success);
        Assert.Equal(ApplicationStatus.UnderReview, app.Status);
        Assert.Equal(RelationshipStage.Interviewing, interviewResult.RelationshipStage);
        Assert.Equal(4, app.Events.Count);

        // 5. Offer Extended
        var offerId = Guid.NewGuid();
        var offerResult = await service.RecordOfferExtendedAsync(new SynchronizeOfferRequest(orgId, app.Id, userId, offerId, "Offered 6 LPA"));
        Assert.True(offerResult.Success);
        Assert.Equal(RelationshipStage.Offered, offerResult.RelationshipStage);
        Assert.Equal(5, app.Events.Count);

        // 6. Hired
        var hireResult = await service.RecordHiredAsync(new SynchronizeHireRequest(orgId, app.Id, userId, "Candidate accepted offer and joined"));
        Assert.True(hireResult.Success);
        Assert.Equal(ApplicationStatus.Hired, app.Status);
        Assert.Equal(RelationshipStage.Hired, hireResult.RelationshipStage);
        Assert.Equal(6, app.Events.Count);

        // Verify full event audit trail is completely preserved
        var eventTypes = app.Events.Select(e => e.EventType).ToList();
        Assert.Contains(ApplicationEventType.Applied, eventTypes);
        Assert.Contains(ApplicationEventType.Shortlisted, eventTypes);
        Assert.Contains(ApplicationEventType.StatusChanged, eventTypes);
        Assert.Contains(ApplicationEventType.Reviewed, eventTypes);
        Assert.Contains(ApplicationEventType.Hired, eventTypes);

        // Verify CRM relationship exists and tracks linked job
        var rel = repo.Relationships[(orgId, app.CandidateProfileId)];
        Assert.NotNull(rel);
        Assert.Equal(RelationshipStage.Hired, rel.Stage);
        Assert.Single(rel.LinkedJobs);
    }

    [Fact]
    public async Task Synchronize_WhenCallerNotMember_ReturnsForbidden()
    {
        var repo = new InMemorySyncRepository();
        var service = new ApplicationCrmSynchronizationService(repo, NullLogger<ApplicationCrmSynchronizationService>.Instance);

        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        // User not added to memberships

        var (app, _) = CreateTestApplication(orgId);
        repo.Applications[app.Id] = app;

        var result = await service.ShortlistAsync(new SynchronizeShortlistRequest(orgId, app.Id, userId));

        Assert.False(result.Success);
        Assert.Equal(ApplicationCrmSyncErrorCodes.Forbidden, result.ErrorCode);
    }

    [Fact]
    public async Task Synchronize_WhenApplicationNotFound_ReturnsNotFound()
    {
        var repo = new InMemorySyncRepository();
        var service = new ApplicationCrmSynchronizationService(repo, NullLogger<ApplicationCrmSynchronizationService>.Instance);

        var orgId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        repo.Memberships.Add((orgId, userId));

        var result = await service.ShortlistAsync(new SynchronizeShortlistRequest(orgId, Guid.NewGuid(), userId));

        Assert.False(result.Success);
        Assert.Equal(ApplicationCrmSyncErrorCodes.NotFound, result.ErrorCode);
    }

    [Fact]
    public async Task ApplyFlow_DuplicateApply_ReturnsExistingDeterministicConflict()
    {
        var appRepo = new InMemoryApplicationRepository();
        var jobRepo = new InMemoryJobPostingRepository();
        var profileRepo = new InMemoryCandidateProfileRepository();

        var candidateId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        // Seed existing application
        var existingApp = CandidateApplication.Create(candidateId, jobId);
        appRepo.Applications[existingApp.Id] = existingApp;

        // Mock readiness
        var mockReadiness = new MockReadinessService(new JobApplicationReadinessResult(
            isSuccess: true,
            isReady: true,
            hasAlreadyApplied: true,
            errorCode: null,
            errorMessage: null,
            hardBlocks: Array.Empty<string>(),
            warnings: Array.Empty<string>(),
            missingFields: Array.Empty<string>(),
            requiredJustInTimeFields: Array.Empty<string>()));

        var service = new ApplyToJobService(appRepo, mockReadiness, jobRepo, profileRepo);

        var result = await service.ApplyAsync(new ApplyToJobRequest(candidateId, jobId));

        Assert.True(result.IsSuccess);
        Assert.True(result.IsDuplicate);
        Assert.Equal(ApplicationErrorCodes.AlreadyApplied, result.ErrorCode);
        Assert.Equal(existingApp.Id, result.ApplicationId);
    }

    [Fact]
    public async Task ApplyFlow_WhenJobNotOpen_ReturnsJobNotOpen()
    {
        var appRepo = new InMemoryApplicationRepository();
        var jobRepo = new InMemoryJobPostingRepository();
        var profileRepo = new InMemoryCandidateProfileRepository();

        var candidateId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        // Job status is Draft / closed
        var jobCtor = typeof(JobPosting).GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance).First();
        var job = (JobPosting)jobCtor.Invoke(null);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Id))!.SetValue(job, jobId);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Status))!.SetValue(job, DraftStatus.Draft);
        jobRepo.Jobs[jobId] = job;

        var mockReadiness = new MockReadinessService(new JobApplicationReadinessResult(
            isSuccess: true,
            isReady: true,
            hasAlreadyApplied: false,
            errorCode: null,
            errorMessage: null,
            hardBlocks: Array.Empty<string>(),
            warnings: Array.Empty<string>(),
            missingFields: Array.Empty<string>(),
            requiredJustInTimeFields: Array.Empty<string>()));

        var service = new ApplyToJobService(appRepo, mockReadiness, jobRepo, profileRepo);

        var result = await service.ApplyAsync(new ApplyToJobRequest(candidateId, jobId));

        Assert.False(result.IsSuccess);
        Assert.Equal(ApplicationErrorCodes.JobNotOpen, result.ErrorCode);
    }

    [Fact]
    public async Task ApplyFlow_WhenHardCredentialMissing_ReturnsHardRequirementMissing()
    {
        var appRepo = new InMemoryApplicationRepository();
        var jobRepo = new InMemoryJobPostingRepository();
        var profileRepo = new InMemoryCandidateProfileRepository();

        var candidateId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        var jobCtor = typeof(JobPosting).GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance).First();
        var job = (JobPosting)jobCtor.Invoke(null);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Id))!.SetValue(job, jobId);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Status))!.SetValue(job, DraftStatus.Published);
        jobRepo.Jobs[jobId] = job;

        var mockReadiness = new MockReadinessService(new JobApplicationReadinessResult(
            isSuccess: false,
            isReady: false,
            hasAlreadyApplied: false,
            errorCode: ApplicationErrorCodes.HardRequirementMissing,
            errorMessage: "Hard requirements not met",
            hardBlocks: new[] { "Missing required Electrician Wireman License" },
            warnings: Array.Empty<string>(),
            missingFields: new[] { "Credential" },
            requiredJustInTimeFields: Array.Empty<string>()));

        var service = new ApplyToJobService(appRepo, mockReadiness, jobRepo, profileRepo);

        var result = await service.ApplyAsync(new ApplyToJobRequest(candidateId, jobId));

        Assert.False(result.IsSuccess);
        Assert.Equal(ApplicationErrorCodes.HardRequirementMissing, result.ErrorCode);
        Assert.Empty(appRepo.Applications);
    }

    [Fact]
    public async Task ApplyFlow_WhenSoftMismatch_ProceedsWithApplication()
    {
        var appRepo = new InMemoryApplicationRepository();
        var jobRepo = new InMemoryJobPostingRepository();
        var profileRepo = new InMemoryCandidateProfileRepository();

        var candidateId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        var jobCtor = typeof(JobPosting).GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance).First();
        var job = (JobPosting)jobCtor.Invoke(null);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Id))!.SetValue(job, jobId);
        typeof(JobPosting).GetProperty(nameof(JobPosting.OrganisationId))!.SetValue(job, Guid.NewGuid());
        typeof(JobPosting).GetProperty(nameof(JobPosting.Status))!.SetValue(job, DraftStatus.Published);
        typeof(JobPosting).GetProperty(nameof(JobPosting.Title))!.SetValue(job, "Electrician");
        jobRepo.Jobs[jobId] = job;

        // Soft mismatch: Candidate misses preferred experience only (IsReady = true with Warnings)
        var mockReadiness = new MockReadinessService(new JobApplicationReadinessResult(
            isSuccess: true,
            isReady: true,
            hasAlreadyApplied: false,
            errorCode: null,
            errorMessage: null,
            hardBlocks: Array.Empty<string>(),
            warnings: new[] { "Preferred 3 years experience, candidate has 2 years" },
            missingFields: Array.Empty<string>(),
            requiredJustInTimeFields: Array.Empty<string>()));

        var service = new ApplyToJobService(appRepo, mockReadiness, jobRepo, profileRepo);

        var result = await service.ApplyAsync(new ApplyToJobRequest(candidateId, jobId));

        Assert.True(result.IsSuccess);
        Assert.Single(appRepo.Applications);
        var created = appRepo.Applications.Values.First();
        Assert.Equal(ApplicationStatus.Applied, created.Status);
    }

    private sealed class MockReadinessService(JobApplicationReadinessResult result) : IJobApplicationReadinessService
    {
        public Task<JobApplicationReadinessResult> PrepareAsync(PrepareJobApplicationRequest request, CancellationToken ct = default)
        {
            return Task.FromResult(result);
        }
    }
}
