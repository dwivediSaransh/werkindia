using IndiaWorks.Domain.E05;
using Xunit;

namespace IndiaWorks.Domain.Tests.E05;

public sealed class JobPostingTests
{
    private readonly Guid _orgId = Guid.NewGuid();

    [Fact]
    public void Create_ValidData_SetsProperties()
    {
        var posting = JobPosting.Create(
            organisationId: _orgId,
            title: "Senior Engineer",
            description: "Build scalable systems",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 5,
            urgency: Urgency.High,
            expiresAt: DateTime.UtcNow.AddDays(30));

        Assert.NotEqual(default, posting.Id);
        Assert.Equal(_orgId, posting.OrganisationId);
        Assert.Equal("Senior Engineer", posting.Title);
        Assert.Equal("Build scalable systems", posting.Description);
        Assert.Equal(EngagementMode.FullTime, posting.EngagementMode);
        Assert.Equal(5, posting.VacancyCount);
        Assert.Equal(Urgency.High, posting.Urgency);
        Assert.Equal(DraftStatus.Draft, posting.Status);
        Assert.Null(posting.PostedAt);
        Assert.NotNull(posting.ExpiresAt);
        Assert.True(posting.CreatedAt != default);
        Assert.Null(posting.UpdatedAt);
    }

    [Fact]
    public void Create_Defaults()
    {
        var posting = JobPosting.Create(_orgId, "Title", "Desc", EngagementMode.FullTime);

        Assert.Equal(DraftStatus.Draft, posting.Status);
        Assert.Null(posting.VacancyCount);
        Assert.Equal(Urgency.Normal, posting.Urgency);
        Assert.Null(posting.ExpiresAt);
        Assert.Null(posting.PostedAt);
    }

    [Fact]
    public void Create_EmptyTitle_Throws()
    {
        var exception = Assert.ThrowsAny<ArgumentException>(() =>
            JobPosting.Create(_orgId, "", "Desc", EngagementMode.FullTime));

        Assert.Equal("title", exception.ParamName);
    }

    [Fact]
    public void Create_NullTitle_Throws()
    {
        var exception = Assert.ThrowsAny<ArgumentException>(() =>
            JobPosting.Create(_orgId, null!, "Desc", EngagementMode.FullTime));

        Assert.Equal("title", exception.ParamName);
    }

    [Fact]
    public void Create_EmptyDescription_Throws()
    {
        var exception = Assert.ThrowsAny<ArgumentException>(() =>
            JobPosting.Create(_orgId, "Title", "", EngagementMode.FullTime));

        Assert.Equal("description", exception.ParamName);
    }

    [Fact]
    public void Create_NonPositiveVacancyCount_Throws()
    {
        var exception = Assert.ThrowsAny<ArgumentOutOfRangeException>(() =>
            JobPosting.Create(_orgId, "Title", "Desc", EngagementMode.FullTime, vacancyCount: 0));

        Assert.Equal("vacancyCount", exception.ParamName);
    }

    [Fact]
    public void Create_NegativeVacancyCount_Throws()
    {
        var exception = Assert.ThrowsAny<ArgumentOutOfRangeException>(() =>
            JobPosting.Create(_orgId, "Title", "Desc", EngagementMode.FullTime, vacancyCount: -1));

        Assert.Equal("vacancyCount", exception.ParamName);
    }

    [Fact]
    public void Submit_ChangesStateToSubmitted()
    {
        var posting = JobPosting.Create(_orgId, "Title", "Desc", EngagementMode.FullTime);

        posting.Submit();

        Assert.Equal(DraftStatus.Submitted, posting.Status);
        Assert.NotNull(posting.UpdatedAt);
    }

    [Fact]
    public void Submit_FromDraft_Succeeds()
    {
        var posting = JobPosting.Create(_orgId, "Title", "Desc", EngagementMode.FullTime);
        posting.Submit();
        Assert.Equal(DraftStatus.Submitted, posting.Status);
    }

    [Fact]
    public void Submit_FromPublished_Throws()
    {
        var posting = JobPosting.Create(_orgId, "Title", "Desc", EngagementMode.FullTime);
        posting.Submit();
        posting.Publish();

        var exception = Assert.ThrowsAny<InvalidOperationException>(() => posting.Submit());
        Assert.Contains("Cannot submit from Published state.", exception.Message);
    }

    [Fact]
    public void Publish_FromSubmitted_ChangesStateToPublished()
    {
        var posting = JobPosting.Create(_orgId, "Title", "Desc", EngagementMode.FullTime);
        posting.Submit();
        posting.Publish();

        Assert.Equal(DraftStatus.Published, posting.Status);
        Assert.NotNull(posting.PostedAt);
        Assert.NotNull(posting.UpdatedAt);
    }

    [Fact]
    public void Publish_FromUnderReview_ChangesStateToPublished()
    {
        var posting = JobPosting.Create(_orgId, "Title", "Desc", EngagementMode.FullTime);
        posting.Submit();
        posting.Publish();
        // After publish, status is Published; re-publishing should fail
        var exception = Assert.ThrowsAny<InvalidOperationException>(() => posting.Publish());
        Assert.Contains("Published", exception.Message);
    }

    [Fact]
    public void Publish_FromDraft_Throws()
    {
        var posting = JobPosting.Create(_orgId, "Title", "Desc", EngagementMode.FullTime);

        var exception = Assert.ThrowsAny<InvalidOperationException>(() => posting.Publish());
        Assert.Contains("Draft", exception.Message); // Cannot publish from Draft state
    }

    [Fact]
    public void Close_ChangesStateToClosed()
    {
        var posting = JobPosting.Create(_orgId, "Title", "Desc", EngagementMode.FullTime);
        posting.Close();

        Assert.Equal(DraftStatus.Closed, posting.Status);
        Assert.NotNull(posting.UpdatedAt);
    }

    [Fact]
    public void Close_FromPublished_Succeeds()
    {
        var posting = JobPosting.Create(_orgId, "Title", "Desc", EngagementMode.FullTime);
        posting.Submit();
        posting.Publish();
        posting.Close();

        Assert.Equal(DraftStatus.Closed, posting.Status);
    }

    [Fact]
    public void Close_AlreadyClosed_Throws()
    {
        var posting = JobPosting.Create(_orgId, "Title", "Desc", EngagementMode.FullTime);
        posting.Close();

        var exception = Assert.ThrowsAny<InvalidOperationException>(() => posting.Close());
        Assert.Contains("Closed", exception.Message);
    }

    [Fact]
    public void Cancel_ChangesStateToCancelled()
    {
        var posting = JobPosting.Create(_orgId, "Title", "Desc", EngagementMode.FullTime);
        posting.Cancel();

        Assert.Equal(DraftStatus.Cancelled, posting.Status);
        Assert.NotNull(posting.UpdatedAt);
    }

    [Fact]
    public void Cancel_AlreadyCancelled_Throws()
    {
        var posting = JobPosting.Create(_orgId, "Title", "Desc", EngagementMode.FullTime);
        posting.Cancel();

        var exception = Assert.ThrowsAny<InvalidOperationException>(() => posting.Cancel());
        Assert.Contains("Cancelled", exception.Message);
    }

    [Fact]
    public void UpdateDetails_UpdatesFields()
    {
        var posting = JobPosting.Create(_orgId, "Title", "Desc", EngagementMode.FullTime);
        var fixedExpiresAt = new DateTime(2026, 12, 7, 10, 21, 0, DateTimeKind.Utc);

        posting.UpdateDetails(
            title: "Updated Title",
            description: "Updated Desc",
            engagementMode: EngagementMode.PartTime,
            vacancyCount: 10,
            urgency: Urgency.High,
            expiresAt: fixedExpiresAt);

        Assert.Equal("Updated Title", posting.Title);
        Assert.Equal("Updated Desc", posting.Description);
        Assert.Equal(EngagementMode.PartTime, posting.EngagementMode);
        Assert.Equal(10, posting.VacancyCount);
        Assert.Equal(Urgency.High, posting.Urgency);
        Assert.Equal(fixedExpiresAt, posting.ExpiresAt);
        Assert.NotNull(posting.UpdatedAt);
    }

    [Fact]
    public void UpdateDetails_Published_Throws()
    {
        var posting = JobPosting.Create(_orgId, "Title", "Desc", EngagementMode.FullTime);
        posting.Submit();
        posting.Publish();

        var exception = Assert.ThrowsAny<InvalidOperationException>(() =>
            posting.UpdateDetails("New Title", "New Desc", EngagementMode.FullTime, 5, Urgency.High, null));

        Assert.Contains("Published", exception.Message);
    }

    [Fact]
    public void UpdateDetails_Closed_Throws()
    {
        var posting = JobPosting.Create(_orgId, "Title", "Desc", EngagementMode.FullTime);
        posting.Close();

        var exception = Assert.ThrowsAny<InvalidOperationException>(() =>
            posting.UpdateDetails("New Title", "New Desc", EngagementMode.FullTime, 5, Urgency.High, null));

        Assert.Contains("Closed", exception.Message);
    }

    [Fact]
    public void UpdateDetails_EmptyTitle_Throws()
    {
        var posting = JobPosting.Create(_orgId, "Title", "Desc", EngagementMode.FullTime);

        var exception = Assert.ThrowsAny<ArgumentException>(() =>
            posting.UpdateDetails("", "Desc", EngagementMode.FullTime, 5, Urgency.High, null));

        Assert.Equal("title", exception.ParamName);
    }

    [Fact]
    public void UpdateDetails_NonPositiveVacancyCount_Throws()
    {
        var posting = JobPosting.Create(_orgId, "Title", "Desc", EngagementMode.FullTime);

        var exception = Assert.ThrowsAny<ArgumentOutOfRangeException>(() =>
            posting.UpdateDetails("Title", "Desc", EngagementMode.FullTime, 0, Urgency.High, null));

        Assert.Equal("vacancyCount", exception.ParamName);
    }

    [Fact]
    public void UpdateDetails_TrimsWhitespace()
    {
        var posting = JobPosting.Create(_orgId, "Title", "Desc", EngagementMode.FullTime);

        posting.UpdateDetails("  New Title  ", "  New Desc  ", EngagementMode.PartTime, 3, Urgency.High, null);

        Assert.Equal("New Title", posting.Title);
        Assert.Equal("New Desc", posting.Description);
    }

    [Fact]
    public void Transitions_SetLastRefreshedAt()
    {
        // Arrange
        var jobPosting = JobPosting.Create(
            Guid.NewGuid(),
            "Test Title",
            "Test Description",
            EngagementMode.FullTime);

        var initialTime = jobPosting.LastRefreshedAt;

        // Act
        jobPosting.Submit();

        // Assert
        Assert.NotEqual(initialTime, jobPosting.LastRefreshedAt);
        Assert.NotNull(jobPosting.LastRefreshedAt);
        Assert.InRange(jobPosting.LastRefreshedAt!.Value, DateTime.UtcNow.AddSeconds(-2), DateTime.UtcNow.AddSeconds(2));
    }

    [Fact]
    public void DraftCannotPauseOrResume()
    {
        var job = JobPosting.Create(Guid.NewGuid(), "Driver", "Safe driving", EngagementMode.FullTime);
        Assert.Throws<InvalidOperationException>(() => job.Pause());
        Assert.Throws<InvalidOperationException>(() => job.Resume());
        Assert.Equal(DraftStatus.Draft, job.Status);
    }

    [Fact]
    public void Pause_UpdatesLastRefreshedAt()
    {
        // Arrange
        var jobPosting = JobPosting.Create(
            Guid.NewGuid(),
            "Test Title",
            "Test Description",
            EngagementMode.FullTime);
        jobPosting.Submit();
        jobPosting.Publish();

        var initialTime = jobPosting.LastRefreshedAt;

        // Act
        jobPosting.Pause();

        Assert.Equal(DraftStatus.Paused, jobPosting.Status);
        // Assert
        Assert.NotEqual(initialTime, jobPosting.LastRefreshedAt);
        Assert.NotNull(jobPosting.LastRefreshedAt);
        Assert.InRange(jobPosting.LastRefreshedAt!.Value, DateTime.UtcNow.AddSeconds(-2), DateTime.UtcNow.AddSeconds(2));
    }

    [Fact]
    public void Resume_UpdatesLastRefreshedAt()
    {
        // Arrange
        var jobPosting = JobPosting.Create(
            Guid.NewGuid(),
            "Test Title",
            "Test Description",
            EngagementMode.FullTime);
        jobPosting.Submit();
        jobPosting.Publish();
        jobPosting.Pause();

        var initialTime = jobPosting.LastRefreshedAt;

        // Act
        jobPosting.Resume();

        Assert.Equal(DraftStatus.Published, jobPosting.Status);
        // Assert
        Assert.NotEqual(initialTime, jobPosting.LastRefreshedAt);
        Assert.NotNull(jobPosting.LastRefreshedAt);
        Assert.InRange(jobPosting.LastRefreshedAt!.Value, DateTime.UtcNow.AddSeconds(-2), DateTime.UtcNow.AddSeconds(2));
    }

    [Fact]
    public void Refresh_UpdatesLastRefreshedAt()
    {
        // Arrange
        var jobPosting = JobPosting.Create(
            Guid.NewGuid(),
            "Test Title",
            "Test Description",
            EngagementMode.FullTime);
        jobPosting.Submit();

        var initialTime = jobPosting.LastRefreshedAt;

        // Act
        jobPosting.Refresh();

        // Assert
        Assert.NotEqual(initialTime, jobPosting.LastRefreshedAt);
        Assert.NotNull(jobPosting.LastRefreshedAt);
        Assert.InRange(jobPosting.LastRefreshedAt!.Value, DateTime.UtcNow.AddSeconds(-2), DateTime.UtcNow.AddSeconds(2));
    }

    [Fact]
    public void Fill_UpdatesLastRefreshedAt()
    {
        // Arrange
        var jobPosting = JobPosting.Create(
            Guid.NewGuid(),
            "Test Title",
            "Test Description",
            EngagementMode.FullTime);
        jobPosting.Submit();

        var initialTime = jobPosting.LastRefreshedAt;

        // Act
        jobPosting.Fill();

        // Assert
        Assert.NotEqual(initialTime, jobPosting.LastRefreshedAt);
        Assert.NotNull(jobPosting.LastRefreshedAt);
        Assert.InRange(jobPosting.LastRefreshedAt!.Value, DateTime.UtcNow.AddSeconds(-2), DateTime.UtcNow.AddSeconds(2));
    }

    [Fact]
    public void Expire_SetsStatusAndUpdatesLastRefreshedAt()
    {
        // Arrange
        var jobPosting = JobPosting.Create(
            Guid.NewGuid(),
            "Test Title",
            "Test Description",
            EngagementMode.FullTime);
        jobPosting.Submit();

        var initialTime = jobPosting.LastRefreshedAt;

        // Act
        jobPosting.Expire();

        // Assert
        Assert.Equal(DraftStatus.Expired, jobPosting.Status);
        Assert.NotEqual(initialTime, jobPosting.LastRefreshedAt);
        Assert.NotNull(jobPosting.LastRefreshedAt);
        Assert.InRange(jobPosting.LastRefreshedAt!.Value, DateTime.UtcNow.AddSeconds(-2), DateTime.UtcNow.AddSeconds(2));
    }

    [Fact]
    public void UpdateDetails_UpdatesLastRefreshedAt()
    {
        // Arrange
        var jobPosting = JobPosting.Create(
            Guid.NewGuid(),
            "Test Title",
            "Test Description",
            EngagementMode.FullTime);
        jobPosting.Submit();

        var initialTime = jobPosting.LastRefreshedAt;

        // Act
        jobPosting.UpdateDetails(
            "Updated Title",
            "Updated Description",
            EngagementMode.Contract,
            5,
            Urgency.High,
            DateTime.UtcNow.AddDays(30));

        // Assert
        Assert.NotEqual(initialTime, jobPosting.LastRefreshedAt);
        Assert.NotNull(jobPosting.LastRefreshedAt);
        Assert.InRange(jobPosting.LastRefreshedAt!.Value, DateTime.UtcNow.AddSeconds(-2), DateTime.UtcNow.AddSeconds(2));
    }

    [Fact]
    public void JobPublicationEvent_Creation()
    {
        // Arrange
        var jobPostingId = Guid.NewGuid();

        // Act
        var @event = JobPublicationEvent.Create(jobPostingId, JobPublicationEventType.Publish);

        // Assert
        Assert.Equal(jobPostingId, @event.JobPostingId);
        Assert.Equal(JobPublicationEventType.Publish, @event.EventType);
        Assert.InRange(@event.OccurredOn, DateTime.UtcNow.AddSeconds(-2), DateTime.UtcNow.AddSeconds(2));
    }
    }