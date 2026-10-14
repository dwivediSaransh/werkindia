using System;
using IndiaWorks.Domain.E09;
using Xunit;

namespace IndiaWorks.Domain.Tests.E09;

public sealed class SavedJobTests
{
    [Fact]
    public void Create_ValidParameters_SetsPropertiesCorrectly()
    {
        var candidateId = Guid.NewGuid();
        var jobId = Guid.NewGuid();
        var savedAt = DateTime.UtcNow.AddMinutes(-5);

        var savedJob = SavedJob.Create(candidateId, jobId, savedAt);

        Assert.Equal(candidateId, savedJob.CandidateProfileId);
        Assert.Equal(jobId, savedJob.JobPostingId);
        Assert.Equal(savedAt, savedJob.SavedAt);
    }

    [Fact]
    public void Create_EmptyCandidateProfileId_ThrowsArgumentException()
    {
        var jobId = Guid.NewGuid();

        var ex = Assert.Throws<ArgumentException>(() =>
            SavedJob.Create(Guid.Empty, jobId));

        Assert.Contains("CandidateProfileId", ex.Message);
    }

    [Fact]
    public void Create_EmptyJobPostingId_ThrowsArgumentException()
    {
        var candidateId = Guid.NewGuid();

        var ex = Assert.Throws<ArgumentException>(() =>
            SavedJob.Create(candidateId, Guid.Empty));

        Assert.Contains("JobPostingId", ex.Message);
    }
}
