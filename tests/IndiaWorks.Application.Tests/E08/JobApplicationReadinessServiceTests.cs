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

public sealed class JobApplicationReadinessServiceTests
{
    private sealed class InMemoryCandidateApplicationRepository : ICandidateApplicationRepository
    {
        private readonly List<CandidateApplication> _applications = new();

        public void Add(CandidateApplication app) => _applications.Add(app);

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

    private (JobApplicationReadinessService service, InMemoryCandidateApplicationRepository appRepo, InMemoryJobPostingRepository jobRepo, InMemoryCandidateProfileRepository profRepo, InMemoryCandidateCredentialRepository credRepo) CreateSut()
    {
        var appRepo = new InMemoryCandidateApplicationRepository();
        var jobRepo = new InMemoryJobPostingRepository();
        var profRepo = new InMemoryCandidateProfileRepository();
        var credRepo = new InMemoryCandidateCredentialRepository();
        var eduRepo = new InMemoryCandidateEducationRepository();
        var skillRepo = new InMemoryCandidateSkillRepository();
        var langRepo = new InMemoryCandidateLanguageRepository();

        var eligibilityService = new CandidateJobEligibilityService(profRepo, credRepo, eduRepo, skillRepo, langRepo, jobRepo);
        var sut = new JobApplicationReadinessService(appRepo, jobRepo, profRepo, eligibilityService);

        return (sut, appRepo, jobRepo, profRepo, credRepo);
    }

    [Fact]
    public async Task PrepareAsync_HappyPath_ReturnsReadyWithNoHardBlocks()
    {
        // Arrange
        var (sut, _, jobRepo, profRepo, credRepo) = CreateSut();
        var candidate = CandidateProfile.Create(Guid.NewGuid(), "Ramesh Kumar");
        profRepo.Add(candidate);

        var job = JobPosting.Create(Guid.NewGuid(), "CNC Operator", "Machining operations", EngagementMode.FullTime, 2);
        job.Submit();
        job.Publish();
        await jobRepo.AddAsync(job);

        // Act
        var result = await sut.PrepareAsync(new PrepareJobApplicationRequest(candidate.Id, job.Id));

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(result.IsReady);
        Assert.False(result.HasAlreadyApplied);
        Assert.Empty(result.HardBlocks);
        Assert.Equal("CNC Operator", result.JobTitle);
    }

    [Fact]
    public async Task PrepareAsync_SoftMismatch_ReturnsWarningAndRemainsAllowed()
    {
        // Arrange
        var (sut, _, jobRepo, profRepo, credRepo) = CreateSut();
        var candidate = CandidateProfile.Create(Guid.NewGuid(), "Anita Sharma");
        profRepo.Add(candidate);

        var job = JobPosting.Create(Guid.NewGuid(), "Accountant", "Accounts management", EngagementMode.FullTime, 1);
        job.Submit();
        job.Publish();
        // Add preferred credential that candidate lacks
        job.JobCredentialRequirements.Add(JobCredentialRequirement.Create(job.Id, credentialTypeId: 501, RequirementLevel.Preferred));
        await jobRepo.AddAsync(job);

        // Act
        var result = await sut.PrepareAsync(new PrepareJobApplicationRequest(candidate.Id, job.Id));

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(result.IsReady);
        Assert.NotEmpty(result.Warnings);
        Assert.Empty(result.HardBlocks);
    }

    [Fact]
    public async Task PrepareAsync_HardCredentialMissing_ReturnsBlockedAndHardRequirementMissing()
    {
        // Arrange
        var (sut, _, jobRepo, profRepo, credRepo) = CreateSut();
        var candidate = CandidateProfile.Create(Guid.NewGuid(), "Vikas Yadav");
        profRepo.Add(candidate);

        var job = JobPosting.Create(Guid.NewGuid(), "Electrician", "Industrial wiring", EngagementMode.FullTime, 1);
        job.Submit();
        job.Publish();
        // Required credential candidate lacks
        job.JobCredentialRequirements.Add(JobCredentialRequirement.Create(job.Id, credentialTypeId: 701, RequirementLevel.Required));
        await jobRepo.AddAsync(job);

        // Act
        var result = await sut.PrepareAsync(new PrepareJobApplicationRequest(candidate.Id, job.Id));

        // Assert
        Assert.False(result.IsSuccess);
        Assert.False(result.IsReady);
        Assert.Equal(ApplicationErrorCodes.HardRequirementMissing, result.ErrorCode);
        Assert.NotEmpty(result.HardBlocks);
    }

    [Fact]
    public async Task PrepareAsync_DuplicateApply_ReturnsAlreadyAppliedResult()
    {
        // Arrange
        var (sut, appRepo, jobRepo, profRepo, _) = CreateSut();
        var candidate = CandidateProfile.Create(Guid.NewGuid(), "Sunil Verma");
        profRepo.Add(candidate);

        var job = JobPosting.Create(Guid.NewGuid(), "Delivery Partner", "Logistics", EngagementMode.FullTime, 5);
        job.Submit();
        job.Publish();
        await jobRepo.AddAsync(job);

        // Seed existing application
        var existingApp = CandidateApplication.Create(candidate.Id, job.Id);
        appRepo.Add(existingApp);

        // Act
        var result = await sut.PrepareAsync(new PrepareJobApplicationRequest(candidate.Id, job.Id));

        // Assert
        Assert.False(result.IsSuccess);
        Assert.False(result.IsReady);
        Assert.True(result.HasAlreadyApplied);
        Assert.Equal(ApplicationErrorCodes.AlreadyApplied, result.ErrorCode);
    }

    [Fact]
    public async Task PrepareAsync_JobNotOpen_ReturnsJobNotOpenError()
    {
        // Arrange
        var (sut, _, jobRepo, profRepo, _) = CreateSut();
        var candidate = CandidateProfile.Create(Guid.NewGuid(), "Pooja Reddy");
        profRepo.Add(candidate);

        var job = JobPosting.Create(Guid.NewGuid(), "Security Guard", "Building security", EngagementMode.FullTime, 1);
        // Kept in Draft status (not published)
        await jobRepo.AddAsync(job);

        // Act
        var result = await sut.PrepareAsync(new PrepareJobApplicationRequest(candidate.Id, job.Id));

        // Assert
        Assert.False(result.IsSuccess);
        Assert.False(result.IsReady);
        Assert.Equal(ApplicationErrorCodes.JobNotOpen, result.ErrorCode);
    }

    [Fact]
    public async Task PrepareAsync_ValidationFailed_WhenIdsEmpty()
    {
        // Arrange
        var (sut, _, _, _, _) = CreateSut();

        // Act
        var result = await sut.PrepareAsync(new PrepareJobApplicationRequest(Guid.Empty, Guid.NewGuid()));

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ApplicationErrorCodes.ValidationFailed, result.ErrorCode);
    }

    [Fact]
    public async Task PrepareAsync_CandidateNotFound_ReturnsCandidateNotFound()
    {
        // Arrange
        var (sut, _, jobRepo, _, _) = CreateSut();
        var job = JobPosting.Create(Guid.NewGuid(), "Welder", "Fabrication", EngagementMode.FullTime, 1);
        job.Submit();
        job.Publish();
        await jobRepo.AddAsync(job);

        // Act
        var result = await sut.PrepareAsync(new PrepareJobApplicationRequest(Guid.NewGuid(), job.Id));

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(ApplicationErrorCodes.CandidateNotFound, result.ErrorCode);
    }

    [Fact]
    public async Task PrepareAsync_WithScreeningQuestions_SurfacesJustInTimeFieldsAndMissingFields()
    {
        // Arrange
        var (sut, _, jobRepo, profRepo, _) = CreateSut();
        var candidate = CandidateProfile.Create(Guid.NewGuid(), "Deepak Joshi");
        profRepo.Add(candidate);

        var job = JobPosting.Create(Guid.NewGuid(), "Field Sales", "Direct client outreach", EngagementMode.FullTime, 3);
        job.Submit();
        job.Publish();
        var q = JobScreeningQuestion.Create(job.Id, "Do you have a two-wheeler?", isRequired: true);
        job.JobScreeningQuestions.Add(q);
        await jobRepo.AddAsync(job);

        // Act without answering
        var result = await sut.PrepareAsync(new PrepareJobApplicationRequest(candidate.Id, job.Id));

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotEmpty(result.RequiredJustInTimeFields);
        Assert.Contains(result.MissingFields, m => m.Contains("two-wheeler"));

        // Act with answer
        var answers = new List<ScreeningAnswerSubmission>
        {
            new(q.Id.ToString(), "Yes", "Pass")
        };
        var answeredResult = await sut.PrepareAsync(new PrepareJobApplicationRequest(candidate.Id, job.Id, answers));
        Assert.True(answeredResult.IsSuccess);
        Assert.DoesNotContain(answeredResult.MissingFields, m => m.Contains("two-wheeler"));
    }
}
