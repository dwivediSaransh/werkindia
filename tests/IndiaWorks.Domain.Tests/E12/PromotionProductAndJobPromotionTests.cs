using System;
using IndiaWorks.Domain.E12;
using Xunit;

namespace IndiaWorks.Domain.Tests.E12;

/// <summary>
/// Domain unit tests for PromotionProduct, JobPromotion, PlacementType, and PromotionStatus (IW8-227 / PROMO-001).
/// </summary>
public sealed class PromotionProductAndJobPromotionTests
{
    private static readonly DateTime FixedNow = new(2026, 10, 17, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void PromotionProduct_Create_WithValidParameters_SetsPropertiesCorrectly()
    {
        // Arrange
        var placement = PlacementType.Featured;
        int durationDays = 14;
        decimal creditCost = 25.50m;
        int maxBoost = 100;
        var start = FixedNow;
        var end = FixedNow.AddDays(30);
        var status = PromotionStatus.Active;

        // Act
        var product = PromotionProduct.Create(
            placementType: placement,
            duration: durationDays,
            creditCost: creditCost,
            boundedMaxBoost: maxBoost,
            startDate: start,
            endDate: end,
            status: status);

        // Assert
        Assert.NotEqual(Guid.Empty, product.Id);
        Assert.Equal(placement, product.PlacementType);
        Assert.Equal(durationDays, product.Duration);
        Assert.Equal(creditCost, product.CreditCost);
        Assert.Equal(maxBoost, product.BoundedMaxBoost);
        Assert.Equal(start, product.StartDate);
        Assert.Equal(end, product.EndDate);
        Assert.Equal(status, product.Status);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void PromotionProduct_Create_InvalidDuration_ThrowsArgumentOutOfRangeException(int duration)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            PromotionProduct.Create(
                PlacementType.Standard,
                duration,
                10m,
                50,
                null,
                null,
                PromotionStatus.Active));
    }

    [Fact]
    public void PromotionProduct_Create_NegativeCreditCost_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            PromotionProduct.Create(
                PlacementType.Standard,
                7,
                -1m,
                50,
                null,
                null,
                PromotionStatus.Active));
    }

    [Fact]
    public void PromotionProduct_Create_NegativeBoundedMaxBoost_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            PromotionProduct.Create(
                PlacementType.Standard,
                7,
                10m,
                -5,
                null,
                null,
                PromotionStatus.Active));
    }

    [Fact]
    public void PromotionProduct_Create_StartDateAfterEndDate_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            PromotionProduct.Create(
                PlacementType.Premium,
                7,
                15m,
                75,
                FixedNow.AddDays(5),
                FixedNow,
                PromotionStatus.Active));
    }

    [Fact]
    public void JobPromotion_Create_WithValidParameters_SetsPropertiesCorrectly()
    {
        // Arrange
        var jobId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var start = FixedNow;
        var end = FixedNow.AddDays(7);
        var status = PromotionStatus.Active;

        // Act
        var promotion = JobPromotion.Create(
            jobPostingId: jobId,
            promotionProductId: productId,
            startDate: start,
            endDate: end,
            status: status);

        // Assert
        Assert.NotEqual(Guid.Empty, promotion.Id);
        Assert.Equal(jobId, promotion.JobPostingId);
        Assert.Equal(productId, promotion.PromotionProductId);
        Assert.Equal(start, promotion.StartDate);
        Assert.Equal(end, promotion.EndDate);
        Assert.Equal(status, promotion.Status);
    }

    [Fact]
    public void JobPromotion_Create_EmptyJobPostingId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            JobPromotion.Create(
                Guid.Empty,
                Guid.NewGuid(),
                FixedNow,
                FixedNow.AddDays(7),
                PromotionStatus.Active));
    }

    [Fact]
    public void JobPromotion_Create_EmptyPromotionProductId_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            JobPromotion.Create(
                Guid.NewGuid(),
                Guid.Empty,
                FixedNow,
                FixedNow.AddDays(7),
                PromotionStatus.Active));
    }

    [Fact]
    public void JobPromotion_Create_StartDateAfterEndDate_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            JobPromotion.Create(
                Guid.NewGuid(),
                Guid.NewGuid(),
                FixedNow.AddDays(10),
                FixedNow,
                PromotionStatus.Active));
    }

    [Fact]
    public void PlacementTypeAndPromotionStatus_EnumValues_AreExpected()
    {
        Assert.True(Enum.IsDefined(typeof(PlacementType), PlacementType.Standard));
        Assert.True(Enum.IsDefined(typeof(PlacementType), PlacementType.Featured));
        Assert.True(Enum.IsDefined(typeof(PlacementType), PlacementType.Premium));

        Assert.True(Enum.IsDefined(typeof(PromotionStatus), PromotionStatus.Inactive));
        Assert.True(Enum.IsDefined(typeof(PromotionStatus), PromotionStatus.Active));
        Assert.True(Enum.IsDefined(typeof(PromotionStatus), PromotionStatus.Expired));
    }
}
