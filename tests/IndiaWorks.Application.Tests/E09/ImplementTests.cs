using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Domain.E09;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E09;

public sealed class SavedJobServiceTests
{
    private sealed class InMemorySavedJobRepository : ISavedJobRepository
    {
        private readonly List<SavedJob> _store = new();

        public Task<bool> ExistsAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken cancellationToken = default)
        {
            var exists = _store.Any(x => x.CandidateProfileId == candidateProfileId && x.JobPostingId == jobPostingId);
            return Task.FromResult(exists);
        }

        public Task<SavedJob?> GetAsync(Guid candidateProfileId, Guid jobPostingId, CancellationToken cancellationToken = default)
        {
            var item = _store.FirstOrDefault(x => x.CandidateProfileId == candidateProfileId && x.JobPostingId == jobPostingId);
            return Task.FromResult(item);
        }

        public Task AddAsync(SavedJob savedJob, CancellationToken cancellationToken = default)
        {
            _store.Add(savedJob);
            return Task.CompletedTask;
        }

        public Task RemoveAsync(SavedJob savedJob, CancellationToken cancellationToken = default)
        {
            _store.RemoveAll(x => x.CandidateProfileId == savedJob.CandidateProfileId && x.JobPostingId == savedJob.JobPostingId);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<SavedJob>> GetByCandidateAsync(
            Guid candidateProfileId, int skip, int take, CancellationToken cancellationToken = default)
        {
            var items = _store
                .Where(x => x.CandidateProfileId == candidateProfileId)
                .OrderByDescending(x => x.SavedAt)
                .Skip(skip)
                .Take(take)
                .ToList();
            return Task.FromResult<IReadOnlyList<SavedJob>>(items);
        }

        public Task<int> CountByCandidateAsync(Guid candidateProfileId, CancellationToken cancellationToken = default)
        {
            var count = _store.Count(x => x.CandidateProfileId == candidateProfileId);
            return Task.FromResult(count);
        }
    }

    [Fact]
    public async Task SaveJobAsync_WhenNotSaved_SavesSuccessfully()
    {
        var repo = new InMemorySavedJobRepository();
        var service = new SavedJobService(repo, NullLogger<SavedJobService>.Instance);
        var candidateId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        var result = await service.SaveJobAsync(new SaveJobRequest(candidateId, jobId));

        Assert.True(result.Success);
        Assert.False(result.AlreadySaved);
        Assert.True(await repo.ExistsAsync(candidateId, jobId));
    }

    [Fact]
    public async Task SaveJobAsync_WhenAlreadySaved_IsIdempotent()
    {
        var repo = new InMemorySavedJobRepository();
        var service = new SavedJobService(repo, NullLogger<SavedJobService>.Instance);
        var candidateId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        await service.SaveJobAsync(new SaveJobRequest(candidateId, jobId));
        var secondResult = await service.SaveJobAsync(new SaveJobRequest(candidateId, jobId));

        Assert.True(secondResult.Success);
        Assert.True(secondResult.AlreadySaved);
        Assert.Equal(1, await repo.CountByCandidateAsync(candidateId));
    }

    [Fact]
    public async Task UnsaveJobAsync_WhenSaved_UnsavesSuccessfully()
    {
        var repo = new InMemorySavedJobRepository();
        var service = new SavedJobService(repo, NullLogger<SavedJobService>.Instance);
        var candidateId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        await service.SaveJobAsync(new SaveJobRequest(candidateId, jobId));
        var unsaveResult = await service.UnsaveJobAsync(new UnsaveJobRequest(candidateId, jobId));

        Assert.True(unsaveResult.Success);
        Assert.True(unsaveResult.WasSaved);
        Assert.False(await repo.ExistsAsync(candidateId, jobId));
    }

    [Fact]
    public async Task UnsaveJobAsync_WhenNotSaved_IsIdempotent()
    {
        var repo = new InMemorySavedJobRepository();
        var service = new SavedJobService(repo, NullLogger<SavedJobService>.Instance);
        var candidateId = Guid.NewGuid();
        var jobId = Guid.NewGuid();

        var unsaveResult = await service.UnsaveJobAsync(new UnsaveJobRequest(candidateId, jobId));

        Assert.True(unsaveResult.Success);
        Assert.False(unsaveResult.WasSaved);
    }

    [Fact]
    public async Task GetMySavedJobsAsync_ReturnsCandidateScopedJobsWithPaging()
    {
        var repo = new InMemorySavedJobRepository();
        var service = new SavedJobService(repo, NullLogger<SavedJobService>.Instance);
        var candidateId = Guid.NewGuid();
        var otherCandidateId = Guid.NewGuid();

        for (int i = 0; i < 5; i++)
        {
            await service.SaveJobAsync(new SaveJobRequest(candidateId, Guid.NewGuid()));
        }
        await service.SaveJobAsync(new SaveJobRequest(otherCandidateId, Guid.NewGuid()));

        var page1 = await service.GetMySavedJobsAsync(candidateId, first: 3);

        Assert.True(page1.Success);
        Assert.Equal(5, page1.TotalCount);
        Assert.Equal(3, page1.Items.Count);
        Assert.NotNull(page1.NextCursor);

        var page2 = await service.GetMySavedJobsAsync(candidateId, first: 3, after: page1.NextCursor);

        Assert.True(page2.Success);
        Assert.Equal(2, page2.Items.Count);
        Assert.Null(page2.NextCursor);
    }

    [Fact]
    public async Task ValidationErrors_WhenEmptyGuidPassed_ReturnsFail()
    {
        var repo = new InMemorySavedJobRepository();
        var service = new SavedJobService(repo, NullLogger<SavedJobService>.Instance);

        var saveResult = await service.SaveJobAsync(new SaveJobRequest(Guid.Empty, Guid.NewGuid()));
        Assert.False(saveResult.Success);
        Assert.Equal(SavedJobErrorCodes.ValidationFailed, saveResult.ErrorCode);

        var unsaveResult = await service.UnsaveJobAsync(new UnsaveJobRequest(Guid.NewGuid(), Guid.Empty));
        Assert.False(unsaveResult.Success);
        Assert.Equal(SavedJobErrorCodes.ValidationFailed, unsaveResult.ErrorCode);
    }
}
