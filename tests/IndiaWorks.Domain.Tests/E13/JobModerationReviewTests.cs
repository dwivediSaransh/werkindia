using IndiaWorks.Domain.E13;
using Xunit;

namespace IndiaWorks.Domain.Tests.E13;

public sealed class JobModerationReviewTests
{
    private readonly Guid _jobPostingId = Guid.NewGuid();

    [Fact]
    public void Create_EmptyJobPostingId_RejectsReview()
    {
        var exception = Assert.Throws<ArgumentException>(() => JobModerationReview.Create(Guid.Empty));
        Assert.Equal("jobPostingId", exception.ParamName);
    }

    [Fact]
    public void Create_DefaultState_IsPending()
    {
        var review = JobModerationReview.Create(_jobPostingId);

        Assert.NotEqual(default, review.Id);
        Assert.Equal(_jobPostingId, review.JobPostingId);
        Assert.Equal(ModerationStatus.Pending, review.Status);
        Assert.Null(review.Reason);
        Assert.True(review.CreatedAt != default);
        Assert.Null(review.UpdatedAt);
    }

    [Fact]
    public void Approve_ValidTransition_Approved()
    {
        var review = JobModerationReview.Create(_jobPostingId);

        review.Approve();

        Assert.Equal(ModerationStatus.Approved, review.Status);
        Assert.NotNull(review.UpdatedAt);
    }

    [Fact]
    public void Approve_WithReason_SetsReason()
    {
        var review = JobModerationReview.Create(_jobPostingId);

        review.Approve("Looks good");

        Assert.Equal("Looks good", review.Reason);
    }

    [Fact]
    public void Approve_AlreadyApproved_Throws()
    {
        var review = JobModerationReview.Create(_jobPostingId);
        review.Approve();

        var exception = Assert.ThrowsAny<InvalidOperationException>(() => review.Approve());
        Assert.Contains("Already", exception.Message);
    }

    [Fact]
    public void Approve_FromRejected_Throws()
    {
        var review = JobModerationReview.Create(_jobPostingId);
        review.Reject("Bad content");

        var exception = Assert.ThrowsAny<InvalidOperationException>(() => review.Approve());
        Assert.Contains("Rejected", exception.Message);
    }

    [Fact]
    public void Reject_ValidTransition_SetsRejected()
    {
        var review = JobModerationReview.Create(_jobPostingId);

        review.Reject("Violates policy");

        Assert.Equal(ModerationStatus.Rejected, review.Status);
        Assert.Equal("Violates policy", review.Reason);
        Assert.NotNull(review.UpdatedAt);
    }

    [Fact]
    public void Reject_NullReason_Throws()
    {
        var review = JobModerationReview.Create(_jobPostingId);

        var exception = Assert.ThrowsAny<ArgumentException>(() => review.Reject(null!));
        Assert.Equal("reason", exception.ParamName);
    }

    [Fact]
    public void Reject_EmptyReason_Throws()
    {
        var review = JobModerationReview.Create(_jobPostingId);

        var exception = Assert.ThrowsAny<ArgumentException>(() => review.Reject(""));
        Assert.Equal("reason", exception.ParamName);
    }

    [Fact]
    public void Reject_AlreadyRejected_Throws()
    {
        var review = JobModerationReview.Create(_jobPostingId);
        review.Reject("Bad content");

        var exception = Assert.ThrowsAny<InvalidOperationException>(() =>
            review.Reject("Another reason"));
        Assert.Contains("Already", exception.Message);
    }

    [Fact]
    public void Suspend_ValidTransition_SetsSuspended()
    {
        var review = JobModerationReview.Create(_jobPostingId);

        review.Suspend("Under investigation");

        Assert.Equal(ModerationStatus.Suspended, review.Status);
        Assert.Equal("Under investigation", review.Reason);
        Assert.NotNull(review.UpdatedAt);
    }

    [Fact]
    public void Suspend_FromApproved_Succeeds()
    {
        var review = JobModerationReview.Create(_jobPostingId);
        review.Approve();

        review.Suspend("Appeal filed");

        Assert.Equal(ModerationStatus.Suspended, review.Status);
    }

    [Fact]
    public void Suspend_AlreadySuspended_Throws()
    {
        var review = JobModerationReview.Create(_jobPostingId);
        review.Suspend("Investigation");

        var exception = Assert.ThrowsAny<InvalidOperationException>(() =>
            review.Suspend("Another"));
        Assert.Contains("Already", exception.Message);
    }
}
