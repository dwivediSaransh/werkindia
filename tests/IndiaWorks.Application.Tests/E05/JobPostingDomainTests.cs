using IndiaWorks.Domain.E05;
using Xunit;

namespace IndiaWorks.Application.Tests.E05;

public sealed class JobPostingDomainTests
{
    private static readonly Guid TestOrgId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public void Create_HappyPath_ReturnsValidJobPosting()
    {
        var posting = JobPosting.Create(
            organisationId: TestOrgId,
            title: "Senior Engineer",
            description: "Build great products",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 3,
            urgency: Urgency.High,
            expiresAt: DateTime.UtcNow.AddDays(30));

        Assert.NotEqual(Guid.Empty, posting.Id);
        Assert.Equal(TestOrgId, posting.OrganisationId);
        Assert.Equal("Senior Engineer", posting.Title);
        Assert.Equal("Build great products", posting.Description);
        Assert.Equal(EngagementMode.FullTime, posting.EngagementMode);
        Assert.Equal(3, posting.VacancyCount);
        Assert.Equal(Urgency.High, posting.Urgency);
        Assert.Equal(DraftStatus.Draft, posting.Status);
        Assert.Null(posting.PostedAt);
        Assert.Equal(DateTime.UtcNow.AddDays(30).Date, posting.ExpiresAt!.Value.Date);
    }

    [Fact]
    public void Create_EmptyTitle_ThrowsArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            JobPosting.Create(TestOrgId, "", "Description", EngagementMode.FullTime));
        Assert.Contains("title", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Create_NullTitle_ThrowsArgumentException()
    {
        var ex = Assert.Throws<ArgumentNullException>(() =>
            JobPosting.Create(TestOrgId, null!, "Description", EngagementMode.FullTime));
        Assert.Contains("title", ex.ParamName, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Create_EmptyDescription_ThrowsArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            JobPosting.Create(TestOrgId, "Title", "", EngagementMode.FullTime));
        Assert.Contains("description", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    

    [Fact]
    public void Create_NegativeVacancyCount_ThrowsArgumentOutOfRangeException()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() =>
            JobPosting.Create(TestOrgId, "Title", "Description", EngagementMode.FullTime, vacancyCount: -1));
        Assert.Contains("vacancyCount", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    

    [Fact]
    public void Submit_HappyPath_TransitionsToSubmitted()
    {
        var posting = JobPosting.Create(TestOrgId, "Title", "Description", EngagementMode.FullTime);
        var before = DateTime.UtcNow.AddSeconds(-1);

        posting.Submit();

        Assert.Equal(DraftStatus.Submitted, posting.Status);
        Assert.True(posting.UpdatedAt >= before);
    }

    [Fact]
    public void Submit_WhenNotDraft_ThrowsInvalidOperationException()
    {
        var posting = JobPosting.Create(TestOrgId, "Title", "Description", EngagementMode.FullTime);
        posting.Submit();
        Assert.Throws<InvalidOperationException>(() => posting.Submit());
    }

    [Fact]
    public void Publish_WhenSubmitted_TransitionsToPublished()
    {
        var posting = JobPosting.Create(TestOrgId, "Title", "Description", EngagementMode.FullTime);
        posting.Submit();
        var before = DateTime.UtcNow.AddSeconds(-1);

        posting.Publish();

        Assert.Equal(DraftStatus.Published, posting.Status);
        Assert.NotNull(posting.PostedAt);
        Assert.True(posting.PostedAt >= before);
        Assert.True(posting.UpdatedAt >= before);
    }

    [Fact]
    public void Publish_WhenUnderReview_TransitionsToPublished()
    {
        var posting = JobPosting.Create(TestOrgId, "Title", "Description", EngagementMode.FullTime);
        posting.Submit();
        // Simulate under review by using reflection to set status (domain invariant test)
        var statusProp = typeof(JobPosting).GetProperty("Status", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)!;
        statusProp.SetValue(posting, DraftStatus.UnderReview);

        posting.Publish();

        Assert.Equal(DraftStatus.Published, posting.Status);
        Assert.NotNull(posting.PostedAt); // Should be set when published
    }

    [Fact]
    public void Publish_WhenDraft_ThrowsInvalidOperationException()
    {
        var posting = JobPosting.Create(TestOrgId, "Title", "Description", EngagementMode.FullTime);
        Assert.Throws<InvalidOperationException>(() => posting.Publish());
    }

    [Fact]
    public void Close_HappyPath_TransitionsToClosed()
    {
        var posting = JobPosting.Create(TestOrgId, "Title", "Description", EngagementMode.FullTime);
        posting.Submit();
        posting.Publish();
        var before = DateTime.UtcNow.AddSeconds(-1);

        posting.Close();

        Assert.Equal(DraftStatus.Closed, posting.Status);
        Assert.True(posting.UpdatedAt >= before);
    }

    [Fact]
    public void Close_WhenAlreadyClosed_ThrowsInvalidOperationException()
    {
        var posting = JobPosting.Create(TestOrgId, "Title", "Description", EngagementMode.FullTime);
        posting.Submit();
        posting.Publish();
        posting.Close();
        Assert.Throws<InvalidOperationException>(() => posting.Close());
    }

    [Fact]
    public void Close_WhenCancelled_ThrowsInvalidOperationException()
    {
        var posting = JobPosting.Create(TestOrgId, "Title", "Description", EngagementMode.FullTime);
        posting.Submit();
        posting.Publish();
        posting.Cancel();
        Assert.Throws<InvalidOperationException>(() => posting.Close());
    }

    [Fact]
    public void Cancel_HappyPath_TransitionsToCancelled()
    {
        var posting = JobPosting.Create(TestOrgId, "Title", "Description", EngagementMode.FullTime);
        posting.Submit();
        posting.Publish();
        var before = DateTime.UtcNow.AddSeconds(-1);

        posting.Cancel();

        Assert.Equal(DraftStatus.Cancelled, posting.Status);
        Assert.True(posting.UpdatedAt >= before);
    }

    [Fact]
    public void Cancel_WhenAlreadyClosed_ThrowsInvalidOperationException()
    {
        var posting = JobPosting.Create(TestOrgId, "Title", "Description", EngagementMode.FullTime);
        posting.Submit();
        posting.Publish();
        posting.Close();
        Assert.Throws<InvalidOperationException>(() => posting.Cancel());
    }

    [Fact]
    public void Cancel_WhenAlreadyCancelled_ThrowsInvalidOperationException()
    {
        var posting = JobPosting.Create(TestOrgId, "Title", "Description", EngagementMode.FullTime);
        posting.Submit();
        posting.Publish();
        posting.Cancel();
        Assert.Throws<InvalidOperationException>(() => posting.Cancel());
    }

    [Fact]
    public void UpdateDetails_HappyPath_UpdatesFields()
    {
        var posting = JobPosting.Create(TestOrgId, "Old Title", "Old Description", EngagementMode.PartTime, vacancyCount: 1, Urgency.Normal);

        posting.UpdateDetails(
            title: "New Title",
            description: "New Description",
            engagementMode: EngagementMode.FullTime,
            vacancyCount: 5,
            urgency: Urgency.High,
            expiresAt: DateTime.UtcNow.AddDays(60));

        Assert.Equal("New Title", posting.Title);
        Assert.Equal("New Description", posting.Description);
        Assert.Equal(EngagementMode.FullTime, posting.EngagementMode);
        Assert.Equal(5, posting.VacancyCount);
        Assert.Equal(Urgency.High, posting.Urgency);
        Assert.NotNull(posting.ExpiresAt);
        Assert.True(posting.UpdatedAt.HasValue);
    }

    [Fact]
    public void UpdateDetails_WhenPublished_ThrowsInvalidOperationException()
    {
        var posting = JobPosting.Create(TestOrgId, "Title", "Description", EngagementMode.FullTime);
        posting.Submit();
        posting.Publish();

        Assert.Throws<InvalidOperationException>(() => posting.UpdateDetails(
            "New Title", "New Description", EngagementMode.FullTime, 5, Urgency.High, null));
    }

    [Fact]
    public void UpdateDetails_WhenClosed_ThrowsInvalidOperationException()
    {
        var posting = JobPosting.Create(TestOrgId, "Title", "Description", EngagementMode.FullTime);
        posting.Submit();
        posting.Publish();
        posting.Close();

        Assert.Throws<InvalidOperationException>(() => posting.UpdateDetails(
            "New Title", "New Description", EngagementMode.FullTime, 5, Urgency.High, null));
    }

    [Fact]
    public void UpdateDetails_WhenCancelled_ThrowsInvalidOperationException()
    {
        var posting = JobPosting.Create(TestOrgId, "Title", "Description", EngagementMode.FullTime);
        posting.Submit();
        posting.Publish();
        posting.Cancel();

        Assert.Throws<InvalidOperationException>(() => posting.UpdateDetails(
            "New Title", "New Description", EngagementMode.FullTime, 5, Urgency.High, null));
    }

    [Fact]
    public void UpdateDetails_NonPositiveVacancyCount_ThrowsArgumentOutOfRangeException()
    {
        var posting = JobPosting.Create(TestOrgId, "Title", "Description", EngagementMode.FullTime);

        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => posting.UpdateDetails(
            "Title", "Description", EngagementMode.FullTime, 0, Urgency.Normal, null));
        Assert.Contains("vacancyCount", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Create_TrimsWhitespaceFromTitleAndDescription()
    {
        var posting = JobPosting.Create(TestOrgId, "  Title  ", "  Description  ", EngagementMode.FullTime);
        Assert.Equal("Title", posting.Title);
        Assert.Equal("Description", posting.Description);
    }

    [Fact]
    public void Create_DefaultUrgencyIsNormal()
    {
        var posting = JobPosting.Create(TestOrgId, "Title", "Description", EngagementMode.FullTime);
        Assert.Equal(Urgency.Normal, posting.Urgency);
    }

    [Fact]
    public void Create_DefaultStatusIsDraft()
    {
        var posting = JobPosting.Create(TestOrgId, "Title", "Description", EngagementMode.FullTime);
        Assert.Equal(DraftStatus.Draft, posting.Status);
    }

    [Fact]
    public void Create_WithoutExpiresAt_SetsNull()
    {
        var posting = JobPosting.Create(TestOrgId, "Title", "Description", EngagementMode.FullTime);
        Assert.Null(posting.ExpiresAt);
    }

    [Fact]
    public void Create_WithExpiresAt_SetsValue()
    {
        var expiry = DateTime.UtcNow.AddDays(30);
        var posting = JobPosting.Create(TestOrgId, "Title", "Description", EngagementMode.FullTime, expiresAt: expiry);
        Assert.NotNull(posting.ExpiresAt);
        Assert.Equal(expiry.Date, posting.ExpiresAt.Value.Date);
    }
}