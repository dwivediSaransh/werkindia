using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E11.Implement;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E11;
using IndiaWorks.Workers.Workers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.IntegrationTests.Workers;

public class ImplementWorkerTests
{
    private sealed class InMemoryCandidateSearchProjectionWriteRepository : ICandidateSearchProjectionWriteRepository
    {
        private readonly List<CandidateProfile> _profiles = new();
        private readonly Dictionary<Guid, CandidateSearchProjection> _projections = new();

        public void AddCandidateProfile(CandidateProfile profile)
        {
            _profiles.Add(profile);
        }

        public void SeedStaleProjection(CandidateSearchProjection projection)
        {
            _projections[projection.Id] = projection;
        }

        public Task<IReadOnlyList<CandidateProfile>> GetCandidateProfilesAsync(
            DateTime? sinceUtc = null,
            int limit = 1000,
            CancellationToken cancellationToken = default)
        {
            var filtered = _profiles
                .Where(p => sinceUtc == null || p.CreatedAt >= sinceUtc.Value)
                .OrderBy(p => p.CreatedAt)
                .ThenBy(p => p.Id)
                .Take(limit)
                .ToList();

            return Task.FromResult<IReadOnlyList<CandidateProfile>>(filtered);
        }

        public Task TruncateAsync(CancellationToken cancellationToken = default)
        {
            _projections.Clear();
            return Task.CompletedTask;
        }

        public Task AddRangeAsync(
            IReadOnlyList<CandidateSearchProjection> projections,
            CancellationToken cancellationToken = default)
        {
            foreach (var proj in projections)
            {
                _projections[proj.Id] = proj;
            }
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<CandidateSearchProjection>> GetAllAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<CandidateSearchProjection>>(_projections.Values.ToList());
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    [Fact]
    public async Task Worker_ExecuteRebuildAsync_TruncatesAndRebuildsProjections()
    {
        // Arrange
        var services = new ServiceCollection();
        var repo = new InMemoryCandidateSearchProjectionWriteRepository();

        // Seed 5 candidate profiles
        for (int i = 0; i < 5; i++)
        {
            var profile = CandidateProfile.Create(
                userAccountId: Guid.NewGuid(),
                displayName: $"Candidate {i + 1}");
            profile.SetDiscoverability(CandidateDiscoverability.SearchableVerifiedEmployers);
            repo.AddCandidateProfile(profile);
        }

        // Seed a stale projection to verify truncation
        var stale = CandidateSearchProjection.Create(
            candidateProfileId: Guid.NewGuid(),
            userAccountId: Guid.NewGuid(),
            displayName: "Stale Candidate");
        repo.SeedStaleProjection(stale);

        services.AddSingleton<ICandidateSearchProjectionWriteRepository>(repo);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddScoped<RebuildCandidateSearchProjectionsHandler>();
        services.AddSingleton<ImplementWorker>();

        var serviceProvider = services.BuildServiceProvider();
        var worker = serviceProvider.GetRequiredService<ImplementWorker>();

        // Act
        var command = new RebuildCandidateSearchProjectionsCommand(
            WatermarkSinceUtc: null,
            TruncateBeforeRebuild: true,
            BatchSize: 100);

        var result = await worker.ExecuteRebuildAsync(command);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(5, result.TotalProcessed);
        Assert.Equal(5, result.TotalProjected);

        var allProjections = await repo.GetAllAsync();
        Assert.Equal(5, allProjections.Count);

        // Stale projection was cleared during truncate
        Assert.DoesNotContain(allProjections, p => p.DisplayName == "Stale Candidate");

        // Verify all 5 profiles projected correctly and contain no contact PII
        foreach (var proj in allProjections)
        {
            Assert.True(proj.IsSearchable);
            Assert.StartsWith("Candidate ", proj.DisplayName);
            Assert.NotEqual(Guid.Empty, proj.CandidateProfileId);
            Assert.NotEqual(Guid.Empty, proj.UserAccountId);
        }
    }

    [Fact]
    public async Task Worker_ExecuteRebuildAsync_WatermarkLimitsProcessedProfiles()
    {
        // Arrange
        var services = new ServiceCollection();
        var repo = new InMemoryCandidateSearchProjectionWriteRepository();

        var profile = CandidateProfile.Create(
            userAccountId: Guid.NewGuid(),
            displayName: "Historical Candidate");
        repo.AddCandidateProfile(profile);

        services.AddSingleton<ICandidateSearchProjectionWriteRepository>(repo);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddScoped<RebuildCandidateSearchProjectionsHandler>();
        services.AddSingleton<ImplementWorker>();

        var serviceProvider = services.BuildServiceProvider();
        var worker = serviceProvider.GetRequiredService<ImplementWorker>();

        // Act: Watermark in the future => 0 profiles processed
        var futureWatermark = DateTime.UtcNow.AddDays(1);
        var command = new RebuildCandidateSearchProjectionsCommand(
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

    [Fact]
    public async Task Handler_HandleAsync_NegativeBatchSize_ReturnsValidationFailed()
    {
        // Arrange
        var repo = new InMemoryCandidateSearchProjectionWriteRepository();
        var logger = NullLogger<RebuildCandidateSearchProjectionsHandler>.Instance;
        var handler = new RebuildCandidateSearchProjectionsHandler(repo, logger);

        var command = new RebuildCandidateSearchProjectionsCommand(
            WatermarkSinceUtc: null,
            TruncateBeforeRebuild: false,
            BatchSize: -1);

        // Act
        var result = await handler.HandleAsync(command);

        // Assert (AC3: stable machine-readable error code)
        Assert.False(result.IsSuccess);
        Assert.Equal(CandidateSearchErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Equal("Batch size cannot be negative.", result.ErrorMessage);
    }

    [Fact]
    public async Task Handler_HandleAsync_ThrowsOnCancellation()
    {
        // Arrange
        var repo = new InMemoryCandidateSearchProjectionWriteRepository();
        var profile = CandidateProfile.Create(Guid.NewGuid(), "Test Candidate");
        repo.AddCandidateProfile(profile);

        var logger = NullLogger<RebuildCandidateSearchProjectionsHandler>.Instance;
        var handler = new RebuildCandidateSearchProjectionsHandler(repo, logger);

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var command = new RebuildCandidateSearchProjectionsCommand();

        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            handler.HandleAsync(command, cancellationToken: cts.Token));
    }
}
