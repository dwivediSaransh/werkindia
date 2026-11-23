using System;
using System.Threading.Tasks;
using IndiaWorks.Domain.E12;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.Infrastructure.Persistence.Repositories.E12;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.Database.E12;

/// <summary>
/// Relational and repository tests for EfPromotionAttributionEventRepository (IW8-231 / PROMO-005).
/// </summary>
public sealed class PromotionAttributionEventRepositoryTests
{
    private static AppDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task AddAsync_And_GetByIdAsync_PersistsAndRetrievesAttributionEvent()
    {
        // Arrange
        using var context = CreateInMemoryDbContext();
        var repository = new EfPromotionAttributionEventRepository(context);

        var promo = JobPromotion.Create(
            jobPostingId: Guid.NewGuid(),
            promotionProductId: Guid.NewGuid(),
            startDate: DateTime.UtcNow,
            endDate: DateTime.UtcNow.AddDays(7),
            status: PromotionStatus.Active);
        await context.JobPromotions.AddAsync(promo);
        await context.SaveChangesAsync();

        var candidateProfileId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var eventType = PromotionAttributionEventType.Click;

        var attributionEvent = PromotionAttributionEvent.Create(
            jobPromotionId: promo.Id,
            eventType: eventType,
            candidateProfileId: candidateProfileId,
            sessionId: sessionId);

        // Act
        await repository.AddAsync(attributionEvent);
        await repository.SaveChangesAsync();

        var retrieved = await repository.GetByIdAsync(attributionEvent.Id);

        // Assert
        Assert.NotNull(retrieved);
        Assert.Equal(attributionEvent.Id, retrieved.Id);
        Assert.Equal(promo.Id, retrieved.JobPromotionId);
        Assert.Equal(candidateProfileId, retrieved.CandidateProfileId);
        Assert.Equal(eventType, retrieved.EventType);
        Assert.Equal(sessionId, retrieved.SessionId);
    }

    [Fact]
    public async Task GetByJobPromotionIdAsync_ReturnsEventsForTargetPromotionOnly()
    {
        // Arrange
        using var context = CreateInMemoryDbContext();
        var repository = new EfPromotionAttributionEventRepository(context);

        var targetPromoId = Guid.NewGuid();
        var otherPromoId = Guid.NewGuid();

        var event1 = PromotionAttributionEvent.Create(targetPromoId, PromotionAttributionEventType.Impression);
        var event2 = PromotionAttributionEvent.Create(targetPromoId, PromotionAttributionEventType.View);
        var otherEvent = PromotionAttributionEvent.Create(otherPromoId, PromotionAttributionEventType.Impression);

        await repository.AddAsync(event1);
        await repository.AddAsync(event2);
        await repository.AddAsync(otherEvent);
        await repository.SaveChangesAsync();

        // Act
        var events = await repository.GetByJobPromotionIdAsync(targetPromoId);

        // Assert
        Assert.Equal(2, events.Count);
        Assert.All(events, e => Assert.Equal(targetPromoId, e.JobPromotionId));
    }

    [Fact]
    public async Task GetByIdAsync_NonExistent_ReturnsNull()
    {
        // Arrange
        using var context = CreateInMemoryDbContext();
        var repository = new EfPromotionAttributionEventRepository(context);

        // Act
        var result = await repository.GetByIdAsync(Guid.NewGuid());

        // Assert
        Assert.Null(result);
    }
}
