using System;
using IndiaWorks.Domain.E10;
using Xunit;

namespace IndiaWorks.Domain.Tests.E10;

public sealed class InterviewTests
{
    private readonly Guid _validAppId = Guid.NewGuid();
    private readonly Guid _validOrgId = Guid.NewGuid();
    private readonly Guid _validUserId = Guid.NewGuid();

    [Fact]
    public void Create_WithValidParameters_SetsPropertiesCorrectly()
    {
        var start = DateTime.UtcNow.AddDays(2);
        var end = start.AddHours(1);

        var interview = Interview.Create(
            candidateApplicationId: _validAppId,
            organisationId: _validOrgId,
            scheduledByUserAccountId: _validUserId,
            interviewType: InterviewType.Video,
            scheduledStartAt: start,
            scheduledEndAt: end,
            timeZoneId: "Asia/Kolkata",
            locationText: "https://meet.google.com/xyz",
            meetingUrlEncrypted: new byte[] { 1, 2, 3 },
            notes: "Initial technical discussion");

        Assert.NotEqual(Guid.Empty, interview.Id);
        Assert.Equal(_validAppId, interview.CandidateApplicationId);
        Assert.Equal(_validOrgId, interview.OrganisationId);
        Assert.Equal(_validUserId, interview.ScheduledByUserAccountId);
        Assert.Equal(InterviewType.Video, interview.InterviewType);
        Assert.Equal(start, interview.ScheduledStartAt);
        Assert.Equal(end, interview.ScheduledEndAt);
        Assert.Equal("Asia/Kolkata", interview.TimeZoneId);
        Assert.Equal("https://meet.google.com/xyz", interview.LocationText);
        Assert.NotNull(interview.MeetingUrlEncrypted);
        Assert.Equal(InterviewStatus.Scheduled, interview.Status);
        Assert.Null(interview.Outcome);
        Assert.Equal("Initial technical discussion", interview.Notes);
        Assert.NotEqual(default, interview.CreatedAt);
        Assert.Null(interview.UpdatedAt);
    }

    [Theory]
    [InlineData("phone", InterviewType.Phone)]
    [InlineData("VIDEO", InterviewType.Video)]
    [InlineData("walk_in", InterviewType.WalkIn)]
    [InlineData("IN_PERSON", InterviewType.InPerson)]
    [InlineData("SCHEDULED", InterviewType.Scheduled)]
    public void Create_NormalizesInterviewType(string inputType, string expectedType)
    {
        var interview = Interview.Create(
            _validAppId,
            _validOrgId,
            _validUserId,
            inputType,
            DateTime.UtcNow.AddDays(1));

        Assert.Equal(expectedType, interview.InterviewType);
    }

    [Fact]
    public void Create_WithEmptyIds_ThrowsArgumentException()
    {
        var start = DateTime.UtcNow.AddDays(1);

        Assert.Throws<ArgumentException>(() =>
            Interview.Create(Guid.Empty, _validOrgId, _validUserId, InterviewType.Phone, start));

        Assert.Throws<ArgumentException>(() =>
            Interview.Create(_validAppId, Guid.Empty, _validUserId, InterviewType.Phone, start));

        Assert.Throws<ArgumentException>(() =>
            Interview.Create(_validAppId, _validOrgId, Guid.Empty, InterviewType.Phone, start));
    }

    [Fact]
    public void Create_WithInvalidInterviewType_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            Interview.Create(_validAppId, _validOrgId, _validUserId, "INVALID_TYPE", DateTime.UtcNow.AddDays(1)));

        Assert.Throws<ArgumentException>(() =>
            Interview.Create(_validAppId, _validOrgId, _validUserId, "", DateTime.UtcNow.AddDays(1)));
    }

    [Fact]
    public void Create_WithEndBeforeStart_ThrowsArgumentException()
    {
        var start = DateTime.UtcNow.AddDays(2);
        var end = start.AddHours(-1);

        Assert.Throws<ArgumentException>(() =>
            Interview.Create(_validAppId, _validOrgId, _validUserId, InterviewType.Video, start, end));
    }

    [Fact]
    public void Reschedule_UpdatesTimeAndStatus()
    {
        var originalStart = DateTime.UtcNow.AddDays(1);
        var interview = Interview.Create(_validAppId, _validOrgId, _validUserId, InterviewType.Phone, originalStart);

        var newStart = DateTime.UtcNow.AddDays(3);
        var newEnd = newStart.AddMinutes(45);

        interview.Reschedule(newStart, newEnd, "Asia/Kolkata", "Office Room 3", "Rescheduled at candidate request");

        Assert.Equal(newStart, interview.ScheduledStartAt);
        Assert.Equal(newEnd, interview.ScheduledEndAt);
        Assert.Equal(InterviewStatus.Rescheduled, interview.Status);
        Assert.Equal("Office Room 3", interview.LocationText);
        Assert.Equal("Rescheduled at candidate request", interview.Notes);
        Assert.NotNull(interview.UpdatedAt);
    }

    [Fact]
    public void Reschedule_WhenCancelledOrCompleted_ThrowsInvalidOperationException()
    {
        var interview = Interview.Create(_validAppId, _validOrgId, _validUserId, InterviewType.Phone, DateTime.UtcNow.AddDays(1));
        interview.Cancel("No longer needed");

        Assert.Throws<InvalidOperationException>(() =>
            interview.Reschedule(DateTime.UtcNow.AddDays(2)));

        var interview2 = Interview.Create(_validAppId, _validOrgId, _validUserId, InterviewType.Phone, DateTime.UtcNow.AddDays(1));
        interview2.Complete("PASSED");

        Assert.Throws<InvalidOperationException>(() =>
            interview2.Reschedule(DateTime.UtcNow.AddDays(2)));
    }

    [Fact]
    public void Cancel_UpdatesStatusAndAppendsReason()
    {
        var interview = Interview.Create(
            _validAppId, _validOrgId, _validUserId, InterviewType.Phone, DateTime.UtcNow.AddDays(1), notes: "Initial note");

        interview.Cancel("Position filled");

        Assert.Equal(InterviewStatus.Cancelled, interview.Status);
        Assert.Contains("Cancelled: Position filled", interview.Notes);
        Assert.NotNull(interview.UpdatedAt);

        // Idempotent cancel
        interview.Cancel("Duplicate call");
        Assert.Equal(InterviewStatus.Cancelled, interview.Status);
    }

    [Fact]
    public void Cancel_WhenCompleted_ThrowsInvalidOperationException()
    {
        var interview = Interview.Create(_validAppId, _validOrgId, _validUserId, InterviewType.Phone, DateTime.UtcNow.AddDays(1));
        interview.Complete("PASSED");

        Assert.Throws<InvalidOperationException>(() => interview.Cancel("Too late"));
    }

    [Fact]
    public void Complete_UpdatesStatusAndOutcome()
    {
        var interview = Interview.Create(_validAppId, _validOrgId, _validUserId, InterviewType.Video, DateTime.UtcNow.AddDays(1));

        interview.Complete("OFFER_RECOMMENDED", "Candidate showed great aptitude");

        Assert.Equal(InterviewStatus.Completed, interview.Status);
        Assert.Equal("OFFER_RECOMMENDED", interview.Outcome);
        Assert.Equal("Candidate showed great aptitude", interview.Notes);
        Assert.NotNull(interview.UpdatedAt);
    }

    [Fact]
    public void MarkNoShow_SetsNoShowStatusAndOutcome()
    {
        var interview = Interview.Create(_validAppId, _validOrgId, _validUserId, InterviewType.Video, DateTime.UtcNow.AddDays(1));

        interview.MarkNoShow("Candidate did not join meeting link");

        Assert.Equal(InterviewStatus.NoShow, interview.Status);
        Assert.Equal("NO_SHOW", interview.Outcome);
        Assert.Contains("Candidate did not join meeting link", interview.Notes);
        Assert.NotNull(interview.UpdatedAt);
    }

    [Fact]
    public void UpdateOutcome_SetsOutcomeProperty()
    {
        var interview = Interview.Create(_validAppId, _validOrgId, _validUserId, InterviewType.Video, DateTime.UtcNow.AddDays(1));

        interview.UpdateOutcome("PASSED", "Strong performance");

        Assert.Equal("PASSED", interview.Outcome);
        Assert.Contains("Strong performance", interview.Notes);
    }
}
