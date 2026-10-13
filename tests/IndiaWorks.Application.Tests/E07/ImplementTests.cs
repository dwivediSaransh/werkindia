using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E07;

public class ImplementTests
{
    private sealed class InMemoryJobPostingRepository : IJobPostingRepository
    {
        private readonly Dictionary<Guid, JobPosting> _store = new();

        public Task AddAsync(JobPosting jobPosting, CancellationToken cancellationToken = default)
        {
            _store[jobPosting.Id] = jobPosting;
            return Task.CompletedTask;
        }

        public Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            _store.TryGetValue(id, out var posting);
            return Task.FromResult(posting);
        }

        public Task<IReadOnlyList<JobPosting>> GetPublishedPostingsAsync(DateTime? sinceUtc = null, int limit = 1000, CancellationToken cancellationToken = default)
        {
            var list = _store.Values
                .Where(p => p.Status == DraftStatus.Published && (sinceUtc == null || p.UpdatedAt >= sinceUtc.Value))
                .Take(limit)
                .ToList();
            return Task.FromResult<IReadOnlyList<JobPosting>>(list);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class InMemoryJobSearchProjectionRepository : IJobSearchProjectionRepository
    {
        private readonly Dictionary<Guid, JobSearchProjection> _store = new();

        public Task<JobSearchProjection?> GetByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
        {
            var match = _store.Values.FirstOrDefault(x => x.JobPostingId == jobPostingId);
            return Task.FromResult(match);
        }

        public Task<JobSearchProjection?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            _store.TryGetValue(id, out var match);
            return Task.FromResult(match);
        }

        public Task UpsertAsync(JobSearchProjection projection, CancellationToken cancellationToken = default)
        {
            _store[projection.Id] = projection;
            return Task.CompletedTask;
        }

        public Task DeleteByJobPostingIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
        {
            var keysToRemove = _store.Where(kvp => kvp.Value.JobPostingId == jobPostingId).Select(kvp => kvp.Key).ToList();
            foreach (var key in keysToRemove)
            {
                _store.Remove(key);
            }
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<JobSearchProjection>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            IReadOnlyList<JobSearchProjection> list = _store.Values.ToList();
            return Task.FromResult(list);
        }

        public Task TruncateAllAsync(CancellationToken cancellationToken = default)
        {
            _store.Clear();
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    [Fact]
    public async Task ProjectJobAsync_PublishedJob_BuildsProjectionAndFacetBridgesWithoutSecrets()
    {
        // Arrange
        var jobRepo = new InMemoryJobPostingRepository();
        var projRepo = new InMemoryJobSearchProjectionRepository();
        var logger = NullLogger<JobSearchProjectorService>.Instance;
        var service = new JobSearchProjectorService(jobRepo, projRepo, logger);

        var orgId = Guid.NewGuid();
        var jobPosting = JobPosting.Create(
            organisationId: orgId,
            title: "Fleet Driver",
            description: "Drive commercial light vehicles across designated delivery hubs.",
            engagementMode: EngagementMode.Contract,
            vacancyCount: 5,
            urgency: Urgency.Urgent
        );
        jobPosting.Submit();
        jobPosting.Publish();

        // Act
        var result = await service.ProjectJobAsync(
            jobPosting: jobPosting,
            organisationName: "Swift Logistics India",
            isOrgVerified: true,
            directEmployer: true,
            minSalary: 22000m,
            maxSalary: 30000m,
            payFrequency: PayFrequency.Monthly
        );

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Projection);
        Assert.Equal("Fleet Driver", result.Projection.Title);
        Assert.Equal("Swift Logistics India", result.Projection.OrganisationName);
        Assert.Equal(22000m, result.Projection.MinSalary);
        Assert.Equal(30000m, result.Projection.MaxSalary);
        Assert.True(result.Projection.IsOrganisationVerified);
        Assert.True(result.Projection.DirectEmployer);

        // Verify stored projection
        var stored = await projRepo.GetByJobPostingIdAsync(jobPosting.Id);
        Assert.NotNull(stored);
        Assert.Equal(jobPosting.Id, stored.JobPostingId);
        Assert.Equal(DraftStatus.Published, stored.Status);

        // Verify no sensitive fields in projection
        var props = typeof(JobSearchReadModel).GetProperties().Select(p => p.Name).ToList();
        var forbidden = new[] { "Password", "Secret", "Token", "RecruiterPhone", "RecruiterEmail" };
        foreach (var f in forbidden)
        {
            Assert.DoesNotContain(props, p => p.Equals(f, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public async Task ProjectJobAsync_UnpublishedJob_RemovesExistingProjection()
    {
        // Arrange
        var jobRepo = new InMemoryJobPostingRepository();
        var projRepo = new InMemoryJobSearchProjectionRepository();
        var logger = NullLogger<JobSearchProjectorService>.Instance;
        var service = new JobSearchProjectorService(jobRepo, projRepo, logger);

        var orgId = Guid.NewGuid();
        var jobPosting = JobPosting.Create(
            organisationId: orgId,
            title: "Warehouse Helper",
            description: "Helper duties.",
            engagementMode: EngagementMode.FullTime
        );

        // Seed an existing projection
        var existing = JobSearchProjection.Create(
            jobPostingId: jobPosting.Id,
            organisationId: orgId,
            organisationName: "Store Corp",
            title: "Warehouse Helper",
            engagementMode: EngagementMode.FullTime,
            workMode: WorkMode.Onsite
        );
        await projRepo.UpsertAsync(existing);

        // Act
        var result = await service.ProjectJobAsync(jobPosting, "Store Corp");

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.Projection);

        var stored = await projRepo.GetByJobPostingIdAsync(jobPosting.Id);
        Assert.Null(stored); // Projection must be removed
    }

    [Fact]
    public async Task RebuildAllAsync_IteratesCanonicalPostingsAndReturnsAccurateCount()
    {
        // Arrange
        var jobRepo = new InMemoryJobPostingRepository();
        var projRepo = new InMemoryJobSearchProjectionRepository();
        var logger = NullLogger<JobSearchProjectorService>.Instance;
        var service = new JobSearchProjectorService(jobRepo, projRepo, logger);

        var orgId = Guid.NewGuid();
        var postings = new List<JobPosting>();
        for (int i = 0; i < 3; i++)
        {
            var p = JobPosting.Create(
                organisationId: orgId,
                title: $"Retail Associate {i}",
                description: $"Retail customer support role {i}",
                engagementMode: EngagementMode.PartTime
            );
            p.Submit();
            p.Publish();
            postings.Add(p);
        }

        // Act
        var result = await service.RebuildAllAsync(postings, _ => "Retail India Pvt Ltd");

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(3, result.RebuiltCount);

        var allProjections = await projRepo.GetAllAsync();
        Assert.Equal(3, allProjections.Count);
    }

    [Fact]
    public async Task ProjectJobByIdAsync_WhenPostingDoesNotExist_ReturnsJobPostingNotFound()
    {
        // Arrange
        var jobRepo = new InMemoryJobPostingRepository();
        var projRepo = new InMemoryJobSearchProjectionRepository();
        var logger = NullLogger<JobSearchProjectorService>.Instance;
        var service = new JobSearchProjectorService(jobRepo, projRepo, logger);

        // Act
        var result = await service.ProjectJobByIdAsync(Guid.NewGuid(), "Sample Org");

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(JobSearchProjectorErrorCodes.JobPostingNotFound, result.ErrorCode);
    }

    [Fact]
    public async Task RebuildJobSearchProjectionsHandler_TruncatesAndRebuilds_Successfully()
    {
        // Arrange
        var jobRepo = new InMemoryJobPostingRepository();
        var projRepo = new InMemoryJobSearchProjectionRepository();
        var serviceLogger = NullLogger<JobSearchProjectorService>.Instance;
        var handlerLogger = NullLogger<RebuildJobSearchProjectionsHandler>.Instance;
        var projectorService = new JobSearchProjectorService(jobRepo, projRepo, serviceLogger);
        var handler = new RebuildJobSearchProjectionsHandler(jobRepo, projRepo, projectorService, handlerLogger);

        var orgId = Guid.NewGuid();
        for (int i = 0; i < 4; i++)
        {
            var p = JobPosting.Create(
                organisationId: orgId,
                title: $"Driver Role {i}",
                description: $"Driver details {i}",
                engagementMode: EngagementMode.Contract
            );
            p.Submit();
            p.Publish();
            await jobRepo.AddAsync(p);
        }

        var command = new RebuildJobSearchProjectionsCommand(
            WatermarkSinceUtc: null,
            TruncateBeforeRebuild: true,
            BatchSize: 100);

        // Act
        var result = await handler.HandleAsync(command);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(4, result.TotalProcessed);
        Assert.Equal(4, result.TotalProjected);

        var projections = await projRepo.GetAllAsync();
        Assert.Equal(4, projections.Count);
    }
}
