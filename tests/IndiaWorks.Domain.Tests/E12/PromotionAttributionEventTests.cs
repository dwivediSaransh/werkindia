using System;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E12;
using Xunit;

namespace IndiaWorks.Domain.Tests.E12;

/// <summary>
/// Domain unit tests for PromotionAttributionEvent, PromotionAttributionEventType (IW8-231 / PROMO-005).
/// Verifies tracking promoted impression/click/view/apply/contact without changing canonical application source history.
/// </summary>
public sealed class PromotionAttributionEventTests
{
    private static readonly DateTime FixedNow = new(2026, 10, 19, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void PromotionAttributionEvent_Create_WithValidParameters_SetsPropertiesCorrectly()
    {
        // Arrange
        var promoId = Guid.NewGuid();
        var candidateId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var eventType = PromotionAttributionEventType.Click;

        // Act
        var attrEvent = PromotionAttributionEvent.Create(
            jobPromotionId: promoId,
            eventType: eventType,
            candidateProfileId: candidateId,
            sessionId: sessionId,
            occurredAt: FixedNow);

        // Assert
        Assert.NotEqual(Guid.Empty, attrEvent.Id);
        Assert.Equal(promoId, attrEvent.JobPromotionId);
        Assert.Equal(eventType, attrEvent.EventType);
        Assert.Equal(candidateId, attrEvent.CandidateProfileId);
        Assert.Equal(sessionId, attrEvent.SessionId);
        Assert.Equal(FixedNow, attrEvent.OccurredAt);
    }

    [Fact]
    public void PromotionAttributionEvent_Create_WithMinimalParameters_DefaultsTimestampAndNullables()
    {
        // Arrange
        var promoId = Guid.NewGuid();
        var eventType = PromotionAttributionEventType.Impression;
        var before = DateTime.UtcNow;

        // Act
        var attrEvent = PromotionAttributionEvent.Create(
            jobPromotionId: promoId,
            eventType: eventType);

        var after = DateTime.UtcNow;

        // Assert
        Assert.NotEqual(Guid.Empty, attrEvent.Id);
        Assert.Equal(promoId, attrEvent.JobPromotionId);
        Assert.Equal(eventType, attrEvent.EventType);
        Assert.Null(attrEvent.CandidateProfileId);
        Assert.Null(attrEvent.SessionId);
        Assert.InRange(attrEvent.OccurredAt, before, after);
    }

    [Fact]
    public void PromotionAttributionEvent_Create_EmptyJobPromotionId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            PromotionAttributionEvent.Create(
                jobPromotionId: Guid.Empty,
                eventType: PromotionAttributionEventType.Impression));
    }

    [Fact]
    public void PromotionAttributionEvent_Create_InvalidEventType_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            PromotionAttributionEvent.Create(
                jobPromotionId: Guid.NewGuid(),
                eventType: (PromotionAttributionEventType)999));
    }

    [Theory]
    [InlineData(PromotionAttributionEventType.Impression)]
    [InlineData(PromotionAttributionEventType.Click)]
    [InlineData(PromotionAttributionEventType.View)]
    [InlineData(PromotionAttributionEventType.Apply)]
    [InlineData(PromotionAttributionEventType.Contact)]
    public void PromotionAttributionEventType_AllExpectedValuesAreSupported(PromotionAttributionEventType type)
    {
        var attrEvent = PromotionAttributionEvent.Create(
            jobPromotionId: Guid.NewGuid(),
            eventType: type);

        Assert.Equal(type, attrEvent.EventType);
    }

    [Fact]
    public void PromotionAttribution_DoesNotMutate_CanonicalApplicationSourceHistory()
    {
        // AC1: Track promoted impression/click/application without changing canonical application source history.
        // Arrange
        var candidateProfileId = Guid.NewGuid();
        var jobPostingId = Guid.NewGuid();
        var promoId = Guid.NewGuid();

        // Create application with canonical organic source (e.g. JobFeed)
        var application = CandidateApplication.Create(
            candidateProfileId: candidateProfileId,
            jobPostingId: jobPostingId,
            source: ApplicationSource.JobFeed);

        var initialSource = application.Source;
        var initialEventCount = application.Events.Count;

        // Act: record promotional attribution event separately
        var promoEvent = PromotionAttributionEvent.Create(
            jobPromotionId: promoId,
            eventType: PromotionAttributionEventType.Apply,
            candidateProfileId: candidateProfileId);

        // Assert: promotion attribution event is recorded independently
        Assert.Equal(promoId, promoEvent.JobPromotionId);
        Assert.Equal(candidateProfileId, promoEvent.CandidateProfileId);
        Assert.Equal(PromotionAttributionEventType.Apply, promoEvent.EventType);

        // Canonical application source and history remain pristine
        Assert.Equal(ApplicationSource.JobFeed, application.Source);
        Assert.Equal(initialSource, application.Source);
        Assert.Equal(initialEventCount, application.Events.Count);
    }
}
