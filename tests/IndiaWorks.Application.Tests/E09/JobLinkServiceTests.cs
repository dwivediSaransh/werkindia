using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E09;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E09;

public sealed class JobLinkServiceTests
{
    private sealed class InMemoryJobLinkRepository : IJobLinkRepository
    {
        private readonly List<JobPublicLink> _publicLinks = new();
        private readonly List<JobShareLink> _shareLinks = new();

        public Task<JobPublicLink?> GetPublicLinkByJobIdAsync(Guid jobPostingId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_publicLinks.FirstOrDefault(x => x.JobPostingId == jobPostingId));
        }

        public Task<JobPublicLink?> GetPublicLinkByCodeAsync(string publicCode, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_publicLinks.FirstOrDefault(x => string.Equals(x.PublicCode, publicCode, StringComparison.OrdinalIgnoreCase)));
        }

        public Task AddPublicLinkAsync(JobPublicLink link, CancellationToken cancellationToken = default)
        {
            _publicLinks.Add(link);
            return Task.CompletedTask;
        }

        public Task AddShareLinkAsync(JobShareLink link, CancellationToken cancellationToken = default)
        {
            _shareLinks.Add(link);
            return Task.CompletedTask;
        }

        public Task<JobShareLink?> GetShareLinkAsync(Guid id, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_shareLinks.FirstOrDefault(x => x.Id == id));
        }
    }

    [Fact]
    public async Task CreateShareLinkAsync_GeneratesPublicAndShareLink()
    {
        var repo = new InMemoryJobLinkRepository();
        var service = new JobLinkService(repo, NullLogger<JobLinkService>.Instance);
        var jobId = Guid.NewGuid();

        var result = await service.CreateShareLinkAsync(new CreateJobShareLinkRequest(jobId, "WhatsApp"));

        Assert.True(result.Success);
        Assert.NotNull(result.ShareLinkId);
        Assert.NotNull(result.ShareUrl);
        Assert.Contains("indiaworks.in/j/", result.ShareUrl);

        var publicLink = await repo.GetPublicLinkByJobIdAsync(jobId);
        Assert.NotNull(publicLink);
    }

    [Theory]
    [InlineData("WhatsApp chat", false)]
    [InlineData("NATIVE", true)]
    public async Task InvalidShareInputCannotLeaveAPublicLink(string channel, bool emptyProfile)
    {
        var repo = new InMemoryJobLinkRepository();
        var service = new JobLinkService(repo, NullLogger<JobLinkService>.Instance);
        var jobId = Guid.NewGuid();
        Guid? profileId = emptyProfile ? Guid.Empty : null;

        var result = await service.CreateShareLinkAsync(new CreateJobShareLinkRequest(jobId, channel, profileId));

        Assert.False(result.Success);
        Assert.Equal(JobLinkErrorCodes.ValidationFailed, result.ErrorCode);
        Assert.Null(await repo.GetPublicLinkByJobIdAsync(jobId));
    }

    [Fact]
    public async Task ResolvePublicJobAsync_WhenActive_ReturnsSuccessWithCanonicalUrl()
    {
        var repo = new InMemoryJobLinkRepository();
        var service = new JobLinkService(repo, NullLogger<JobLinkService>.Instance);
        var jobId = Guid.NewGuid();
        var link = JobPublicLink.Create(jobId, "CODE123", "software-engineer");
        await repo.AddPublicLinkAsync(link);

        var result = await service.ResolvePublicJobAsync("CODE123");

        Assert.True(result.Success);
        Assert.Equal(jobId, result.JobPostingId);
        Assert.Equal("software-engineer", result.Slug);
        Assert.Equal("https://indiaworks.in/j/CODE123", result.CanonicalUrl);
    }

    [Fact]
    public async Task ResolvePublicJobAsync_WhenInactive_ReturnsInactiveError()
    {
        var repo = new InMemoryJobLinkRepository();
        var service = new JobLinkService(repo, NullLogger<JobLinkService>.Instance);
        var jobId = Guid.NewGuid();
        var link = JobPublicLink.Create(jobId, "INACTIVE01", "driver", isActive: false);
        await repo.AddPublicLinkAsync(link);

        var result = await service.ResolvePublicJobAsync("INACTIVE01");

        Assert.False(result.Success);
        Assert.Equal(JobLinkErrorCodes.Inactive, result.ErrorCode);
    }

    [Fact]
    public async Task ResolvePublicJobAsync_WhenNotFound_ReturnsNotFoundError()
    {
        var repo = new InMemoryJobLinkRepository();
        var service = new JobLinkService(repo, NullLogger<JobLinkService>.Instance);

        var result = await service.ResolvePublicJobAsync("DOES_NOT_EXIST");

        Assert.False(result.Success);
        Assert.Equal(JobLinkErrorCodes.NotFound, result.ErrorCode);
    }

    [Fact]
    public async Task ValidationErrors_EmptyParameters_ReturnFail()
    {
        var repo = new InMemoryJobLinkRepository();
        var service = new JobLinkService(repo, NullLogger<JobLinkService>.Instance);

        var createResult = await service.CreateShareLinkAsync(new CreateJobShareLinkRequest(Guid.Empty, "WHATSAPP"));
        Assert.False(createResult.Success);
        Assert.Equal(JobLinkErrorCodes.ValidationFailed, createResult.ErrorCode);

        var resolveResult = await service.ResolvePublicJobAsync("   ");
        Assert.False(resolveResult.Success);
        Assert.Equal(JobLinkErrorCodes.ValidationFailed, resolveResult.ErrorCode);
    }
}
