using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Application.Features.E08.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E08;

namespace IndiaWorks.Application.Tests.E08;

public sealed class ApplyToJobServiceTests
{
    private sealed class InMemoryCandidateApplicationRepository : ICandidateApplicationRepository
    {
        private readonly List<CandidateApplication> _applications = new();

        public IReadOnlyList<CandidateApplication> Stored => _applications.AsReadOnly();

        public Task<CandidateApplication?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            return Task.FromResult(_applications.FirstOrDefault(a => a.Id == id));
        }

        public Task<CandidateApplication?> GetByCandidateAndJobAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken ct = default)
        {
            return Task.FromResult(_applications.FirstOrDefault(a =>
                a.CandidateProfileId == candidateProfileId &&
                a.JobPostingId == jobPostingId &&
                a.Status != ApplicationStatus.Withdrawn));
        }

        public Task<bool> HasAppliedAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken ct = default)
        {
            var exists = _applications.Any(a =>
                a.CandidateProfileId == candidateProfileId &&
                a.JobPostingId == jobPostingId &&
                a.Status != ApplicationStatus.Withdrawn);
            return Task.FromResult(exists);
        }

        public Task<IReadOnlyList<CandidateApplication>> GetByCandidateProfileIdAsync(Guid candidateProfileId, int skip, int take, CancellationToken ct = default)
        {
            IReadOnlyList<CandidateApplication> list = _applications
                .Where(a => a.CandidateProfileId == candidateProfileId)
                .OrderByDescending(a => a.AppliedAt)
                .Skip(skip)
                .Take(take)
                .ToList();
            return Task.FromResult(list);
        }

        public Task<int> CountByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken ct = default)
        {
            return Task.FromResult(_applications.Count(a => a.CandidateProfileId == candidateProfileId));
        }

        public Task AddAsync(CandidateApplication application, CancellationToken ct = default)
        {
            _applications.Add(application);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class InMemoryJobPostingRepository : IJobPostingRepository
    {
        private readonly Dictionary<Guid, JobPosting> _postings = new();

        public Task AddAsync(JobPosting jobPosting, CancellationToken cancellationToken = default)
        {
            _postings[jobPosting.Id] = jobPosting;
            return Task.CompletedTask;
        }

        public Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            _postings.TryGetValue(id, out var p);
            return Task.FromResult(p);
        }

        public Task<IReadOnlyList<JobPosting>> GetPublishedPostingsAsync(DateTime? sinceUtc = null, int limit = 1000, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<JobPosting> list = _postings.Values
                .Where(p => p.Status == DraftStatus.Published)
                .Take(limit)
                .ToList();
            return Task.FromResult(list);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryCandidateProfileRepository : ICandidateProfileRepository
    {
        private readonly Dictionary<Guid, CandidateProfile> _profiles = new();

        public void Add(CandidateProfile profile) => _profiles[profile.Id] = profile;

        public Task<CandidateProfile?> GetByIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
        {
            _profiles.TryGetValue(candidateProfileId, out var profile);
            return Task.FromResult(profile);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryCandidateCredentialRepository : ICandidateCredentialRepository
    {
        private readonly List<CandidateCredential> _credentials = new();

        public void Add(CandidateCredential credential) => _credentials.Add(credential);

        public Task<IReadOnlyList<CandidateCredential>> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<CandidateCredential> list = _credentials.Where(c => c.CandidateProfileId == candidateProfileId).ToList();
            return Task.FromResult(list);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryCandidateEducationRepository : ICandidateEducationRepository
    {
        private readonly List<CandidateEducation> _educations = new();

        public void Add(CandidateEducation education) => _educations.Add(education);

        public Task<IReadOnlyList<CandidateEducation>> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<CandidateEducation> list = _educations.Where(e => e.CandidateProfileId == candidateProfileId).ToList();
            return Task.FromResult(list);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryCandidateSkillRepository : ICandidateSkillRepository
    {
        private readonly List<CandidateSkill> _skills = new();

        public void Add(CandidateSkill skill) => _skills.Add(skill);

        public Task<IReadOnlyList<CandidateSkill>> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<CandidateSkill> list = _skills.Where(s => s.CandidateProfileId == candidateProfileId).ToList();
            return Task.FromResult(list);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryCandidateLanguageRepository : ICandidateLanguageRepository
    {
        private readonly List<CandidateLanguage> _languages = new();

        public void Add(CandidateLanguage language) => _languages.Add(language);

        public Task<IReadOnlyList<CandidateLanguage>> GetByCandidateProfileIdAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
        {
            IReadOnlyList<CandidateLanguage> list = _languages.Where(l => l.CandidateProfileId == candidateProfileId).ToList();
            return Task.FromResult(list);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private (ApplyToJobService service, InMemoryCandidateApplicationRepository appRepo, InMemoryJobPostingRepository jobRepo, InMemoryCandidateProfileRepository profRepo) CreateSut()
    {
        var appRepo = new InMemoryCandidateApplicationRepository();
        var jobRepo = new InMemoryJobPostingRepository();
        var profRepo = new InMemoryCandidateProfileRepository();
        var credRepo = new InMemoryCandidateCredentialRepository();
        var eduRepo = new InMemoryCandidateEducationRepository();
        var skillRepo = new InMemoryCandidateSkillRepository();
        var langRepo = new InMemoryCandidateLanguageRepository();

        var eligibilityService = new CandidateJobEligibilityService(profRepo, credRepo, eduRepo, skillRepo, langRepo, jobRepo);
        var readinessService = new JobApplicationReadinessService(appRepo, jobRepo, profRepo, eligibilityService);
        var sut = new ApplyToJobService(appRepo, readinessService, jobRepo, profRepo);

        return (sut, appRepo, jobRepo, profRepo);
    }

    [Fact]
    public async Task ApplyAsync_HappyPath_CreatesApplicationSnapshotAndAppliedEventAtomically()
    {
        // Arrange
        var (sut, appRepo, jobRepo, profRepo) = CreateSut();
        var candidate = CandidateProfile.Create(Guid.NewGuid(), "Rahul Mehra");
        profRepo.Add(candidate);

        var job = JobPosting.Create(Guid.NewGuid(), "Lathe Operator", "Precision machining", EngagementMode.FullTime, 2);
        job.Submit();
        job.Publish();
        await jobRepo.AddAsync(job);

        // Act
        var request = new ApplyToJobRequest(candidate.Id, job.Id, ApplicationSource.JobFeed);
        var result = await sut.ApplyAsync(request);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.ApplicationId);
        Assert.Equal(ApplicationStatus.Applied, result.Status);
        Assert.False(result.IsDuplicate);

        Assert.Single(appRepo.Stored);
        var created = appRepo.Stored[0];
        Assert.Equal(candidate.Id, created.CandidateProfileId);
        Assert.Equal(job.Id, created.JobPostingId);
        Assert.NotNull(created.Snapshot);
        Assert.Single(created.Events);
        Assert.Equal(ApplicationEventType.Applied, created.Events.First().EventType);
    }

    [Fact]
    public async Task ApplyAsync_DuplicateApply_ReturnsDuplicateResultWithoutSecondRow()
    {
        // Arrange
        var (sut, appRepo, jobRepo, profRepo) = CreateSut();
        var candidate = CandidateProfile.Create(Guid.NewGuid(), "Rohit Sharma");
        profRepo.Add(candidate);

        var job = JobPosting.Create(Guid.NewGuid(), "Quality Inspector", "Component checking", EngagementMode.FullTime, 1);
        job.Submit();
        job.Publish();
        await jobRepo.AddAsync(job);

        // First apply
        var firstResult = await sut.ApplyAsync(new ApplyToJobRequest(candidate.Id, job.Id));
        Assert.True(firstResult.IsSuccess);

        // Second apply (duplicate)
        var secondResult = await sut.ApplyAsync(new ApplyToJobRequest(candidate.Id, job.Id));

        // Assert
        Assert.True(secondResult.IsSuccess);
        Assert.True(secondResult.IsDuplicate);
        Assert.Equal(firstResult.ApplicationId, secondResult.ApplicationId);
        Assert.Equal(ApplicationErrorCodes.AlreadyApplied, secondResult.ErrorCode);
        Assert.Single(appRepo.Stored); // Only 1 row in repository
    }

    [Fact]
    public async Task ApplyAsync_HardRequirementMissing_FailsWithoutCreatingApplication()
    {
        // Arrange
        var (sut, appRepo, jobRepo, profRepo) = CreateSut();
        var candidate = CandidateProfile.Create(Guid.NewGuid(), "Kavita Singh");
        profRepo.Add(candidate);

        var job = JobPosting.Create(Guid.NewGuid(), "Crane Operator", "Port crane operations", EngagementMode.FullTime, 1);
        job.Submit();
        job.Publish();
        // Mandatory credential missing
        job.JobCredentialRequirements.Add(JobCredentialRequirement.Create(job.Id, credentialTypeId: 901, RequirementLevel.Required));
        await jobRepo.AddAsync(job);

        // Act
        var result = await sut.ApplyAsync(new ApplyToJobRequest(candidate.Id, job.Id));

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ApplicationErrorCodes.HardRequirementMissing, result.ErrorCode);
        Assert.Empty(appRepo.Stored);
    }

    [Fact]
    public async Task ApplyAsync_JobNotOpen_FailsWithoutCreatingApplication()
    {
        // Arrange
        var (sut, appRepo, jobRepo, profRepo) = CreateSut();
        var candidate = CandidateProfile.Create(Guid.NewGuid(), "Manoj Bajpai");
        profRepo.Add(candidate);

        var job = JobPosting.Create(Guid.NewGuid(), "Store Keeper", "Warehouse storage", EngagementMode.FullTime, 1);
        // Remains in Draft
        await jobRepo.AddAsync(job);

        // Act
        var result = await sut.ApplyAsync(new ApplyToJobRequest(candidate.Id, job.Id));

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ApplicationErrorCodes.JobNotOpen, result.ErrorCode);
        Assert.Empty(appRepo.Stored);
    }

    [Fact]
    public async Task ApplyAsync_WithScreeningAnswers_AttachesAnswersCorrectly()
    {
        // Arrange
        var (sut, appRepo, jobRepo, profRepo) = CreateSut();
        var candidate = CandidateProfile.Create(Guid.NewGuid(), "Shubham Gill");
        profRepo.Add(candidate);

        var job = JobPosting.Create(Guid.NewGuid(), "Store Assistant", "Retail duties", EngagementMode.FullTime, 1);
        job.Submit();
        job.Publish();
        await jobRepo.AddAsync(job);

        var answers = new List<ScreeningAnswerSubmission>
        {
            new("night_shift", "{\"available\":true}", "Pass"),
            new("english_level", "{\"level\":\"Intermediate\"}", "Pass")
        };

        // Act
        var result = await sut.ApplyAsync(new ApplyToJobRequest(candidate.Id, job.Id, ApplicationSource.Share, answers));

        // Assert
        Assert.True(result.IsSuccess);
        var created = appRepo.Stored[0];
        Assert.Equal(2, created.RequirementAnswers.Count);
        Assert.Contains(created.RequirementAnswers, a => a.RequirementKey == "night_shift");
        Assert.Contains(created.RequirementAnswers, a => a.RequirementKey == "english_level");
    }
}
