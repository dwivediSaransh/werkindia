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
using IndiaWorks.Workers.Workers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.IntegrationTests.Workers;

public class JobSearchProjectionRebuildWorkerTests
{
    private sealed class InMemoryJobPostingRepository : IJobPostingRepository
    {
        private readonly List<JobPosting> _store = new();

        public Task AddAsync(JobPosting jobPosting, CancellationToken cancellationToken = default)
        {
            _store.Add(jobPosting);
            return Task.CompletedTask;
        }

        public Task<JobPosting?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var match = _store.FirstOrDefault(x => x.Id == id);
            return Task.FromResult(match);
        }

        public Task<IReadOnlyList<JobPosting>> GetPublishedPostingsAsync(
            DateTime? sinceUtc = null,
            int limit = 1000,
            CancellationToken cancellationToken = default)
        {
            var filtered = _store
                .Where(p => p.Status == DraftStatus.Published && (sinceUtc == null || p.UpdatedAt >= sinceUtc.Value))
                .Take(limit)
                .ToList();
            return Task.FromResult<IReadOnlyList<JobPosting>>(filtered);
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
    public async Task Worker_ExecuteRebuildAsync_TruncatesAndRebuildsPublishedJobs()
    {
        // Arrange
        var services = new ServiceCollection();
        var jobRepo = new InMemoryJobPostingRepository();
        var projRepo = new InMemoryJobSearchProjectionRepository();

        // Seed some jobs
        var orgId = Guid.NewGuid();
        for (int i = 0; i < 5; i++)
        {
            var job = JobPosting.Create(
                organisationId: orgId,
                title: $"Field Technician {i}",
                description: $"Technician description {i}",
                engagementMode: EngagementMode.Contract,
                vacancyCount: 2,
                urgency: Urgency.Urgent
            );
            job.Submit();
            job.Publish();
            await jobRepo.AddAsync(job);
        }

        // Seed an existing outdated projection
        var staleProj = JobSearchProjection.Create(
            jobPostingId: Guid.NewGuid(),
            organisationId: orgId,
            organisationName: "Old Org",
            title: "Stale Role",
            engagementMode: EngagementMode.PartTime,
            workMode: WorkMode.Onsite
        );
        await projRepo.UpsertAsync(staleProj);

        services.AddSingleton<IJobPostingRepository>(jobRepo);
        services.AddSingleton<IJobSearchProjectionRepository>(projRepo);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddScoped<JobSearchProjectorService>();
        services.AddScoped<RebuildJobSearchProjectionsHandler>();
        services.AddSingleton<JobSearchProjectionRebuildWorker>();

        var serviceProvider = services.BuildServiceProvider();
        var worker = serviceProvider.GetRequiredService<JobSearchProjectionRebuildWorker>();

        // Act
        var command = new RebuildJobSearchProjectionsCommand(
            WatermarkSinceUtc: null,
            TruncateBeforeRebuild: true,
            BatchSize: 100);

        var result = await worker.ExecuteRebuildAsync(command);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(5, result.TotalProcessed);
        Assert.Equal(5, result.TotalProjected);

        var allProjections = await projRepo.GetAllAsync();
        Assert.Equal(5, allProjections.Count);
        // Stale projection was cleared during truncate
        Assert.DoesNotContain(allProjections, p => p.Title == "Stale Role");
    }

    [Fact]
    public async Task Worker_ExecuteRebuildAsync_WatermarkLimitsProcessedPostings()
    {
        // Arrange
        var services = new ServiceCollection();
        var jobRepo = new InMemoryJobPostingRepository();
        var projRepo = new InMemoryJobSearchProjectionRepository();

        var orgId = Guid.NewGuid();
        var job = JobPosting.Create(
            organisationId: orgId,
            title: "Security Guard",
            description: "Guard duties",
            engagementMode: EngagementMode.FullTime
        );
        job.Submit();
        job.Publish();
        await jobRepo.AddAsync(job);

        services.AddSingleton<IJobPostingRepository>(jobRepo);
        services.AddSingleton<IJobSearchProjectionRepository>(projRepo);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddScoped<JobSearchProjectorService>();
        services.AddScoped<RebuildJobSearchProjectionsHandler>();
        services.AddSingleton<JobSearchProjectionRebuildWorker>();

        var serviceProvider = services.BuildServiceProvider();
        var worker = serviceProvider.GetRequiredService<JobSearchProjectionRebuildWorker>();

        // Act: Watermark in the future => 0 postings processed
        var futureWatermark = DateTime.UtcNow.AddDays(1);
        var command = new RebuildJobSearchProjectionsCommand(
            WatermarkSinceUtc: futureWatermark,
            TruncateBeforeRebuild: false,
            BatchSize: 50);

        var result = await worker.ExecuteRebuildAsync(command);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(0, result.TotalProcessed);
        Assert.Equal(0, result.TotalProjected);
        Assert.Equal(futureWatermark, result.WatermarkUtc);
    }
}
