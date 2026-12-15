using System;
using IndiaWorks.Domain.E08;
using Xunit;

namespace IndiaWorks.Domain.Tests.E08;

public class CandidateApplicationTests
{
    [Fact]
    public void Create_ValidParameters_InstantiatesWithDefaultStatusApplied()
    {
        var candidateId = Guid.NewGuid();
        var jobId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        var application = CandidateApplication.Create(
            candidateId,
            jobId,
            ApplicationSource.Share,
            profileVersion: 2,
            jobVersion: new byte[] { 0x01, 0x02 },
            appliedAt: now);

        Assert.NotEqual(Guid.Empty, application.Id);
        Assert.Equal(candidateId, application.CandidateProfileId);
        Assert.Equal(jobId, application.JobPostingId);
        Assert.Equal(ApplicationStatus.Applied, application.Status);
        Assert.Equal(ApplicationSource.Share, application.Source);
        Assert.Equal(now, application.AppliedAt);
        Assert.Equal(now, application.LastStatusAt);
        Assert.Null(application.WithdrawnAt);
        Assert.Equal(2, application.CandidateProfileVersion);
        Assert.Equal(new byte[] { 0x01, 0x02 }, application.JobPostingVersion);
    }

    [Fact]
    public void Create_EmptyCandidateProfileId_ThrowsArgumentException()
    {
        var jobId = Guid.NewGuid();

        var ex = Assert.Throws<ArgumentException>(() =>
            CandidateApplication.Create(Guid.Empty, jobId));

        Assert.Equal("candidateProfileId", ex.ParamName);
    }

    [Fact]
    public void Create_EmptyJobPostingId_ThrowsArgumentException()
    {
        var candidateId = Guid.NewGuid();

        var ex = Assert.Throws<ArgumentException>(() =>
            CandidateApplication.Create(candidateId, Guid.Empty));

        Assert.Equal("jobPostingId", ex.ParamName);
    }

    [Fact]
    public void UpdateStatus_TransitionsStatusAndUpdatesLastStatusAt()
    {
        var application = CandidateApplication.Create(Guid.NewGuid(), Guid.NewGuid());
        var newTime = DateTime.UtcNow.AddHours(2);

        application.UpdateStatus(ApplicationStatus.Shortlisted, newTime);

        Assert.Equal(ApplicationStatus.Shortlisted, application.Status);
        Assert.Equal(newTime, application.LastStatusAt);
        Assert.Null(application.WithdrawnAt);
    }

    [Fact]
    public void Withdraw_SetsStatusToWithdrawnAndPopulatesWithdrawnAt()
    {
        var application = CandidateApplication.Create(Guid.NewGuid(), Guid.NewGuid());
        var withdrawTime = DateTime.UtcNow.AddDays(1);

        application.Withdraw(withdrawTime);

        Assert.Equal(ApplicationStatus.Withdrawn, application.Status);
        Assert.Equal(withdrawTime, application.LastStatusAt);
        Assert.Equal(withdrawTime, application.WithdrawnAt);
    }
}
