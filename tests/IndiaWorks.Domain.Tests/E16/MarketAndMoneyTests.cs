using IndiaWorks.Domain.E16;
using Xunit;

namespace IndiaWorks.Domain.Tests.E16;

public sealed class MarketAndMoneyTests
{
    private static readonly DateTime Now = new(2027, 1, 2, 9, 30, 0, DateTimeKind.Utc);

    [Fact]
    public void Market_Create_NormalizesCountryCurrencyAndProvider()
    {
        var market = Market.Create(
            Guid.NewGuid(),
            " in ",
            "inr",
            "en-IN",
            "Asia/Kolkata",
            "razorpay",
            true,
            Now);

        Assert.Equal("IN", market.CountryCode);
        Assert.Equal("INR", market.Currency);
        Assert.Equal("en-IN", market.Locale);
        Assert.Equal("Asia/Kolkata", market.TimeZone);
        Assert.Equal("RAZORPAY", market.ProviderCode);
        Assert.True(market.Enabled);
        Assert.Equal(Now, market.CreatedAt);
    }

    [Fact]
    public void Market_RejectsInvalidCountryCurrencyOrBlankFields()
    {
        Assert.Throws<ArgumentException>(() =>
            Market.Create(Guid.NewGuid(), "IND", "INR", "en-IN", "Asia/Kolkata", "RAZORPAY", true, Now));
        Assert.Throws<ArgumentException>(() =>
            Market.Create(Guid.NewGuid(), "IN", "IN", "en-IN", "Asia/Kolkata", "RAZORPAY", true, Now));
        Assert.Throws<ArgumentException>(() =>
            Market.Create(Guid.NewGuid(), "IN", "INR", " ", "Asia/Kolkata", "RAZORPAY", true, Now));
    }

    [Fact]
    public void Market_ActivateAndDeactivate_UpdateTimestamp()
    {
        var market = Market.Create(
            Guid.NewGuid(),
            "JP",
            "JPY",
            "ja-JP",
            "Asia/Tokyo",
            "FAKE",
            false,
            Now);

        Assert.False(market.Enabled);
        market.Activate(Now.AddMinutes(1));
        Assert.True(market.Enabled);
        Assert.Equal(Now.AddMinutes(1), market.UpdatedAt);

        market.Deactivate(Now.AddMinutes(2));
        Assert.False(market.Enabled);
        Assert.Equal(Now.AddMinutes(2), market.UpdatedAt);
    }

    [Theory]
    [InlineData("INR", 100.50, 10050)]
    [InlineData("JPY", 1000, 1000)]
    public void Money_ToMinorUnits_UsesCurrencyPrecision(string currency, decimal amount, long expected)
    {
        var money = Money.Create(amount, currency);

        Assert.Equal(expected, money.ToMinorUnits());
    }

    [Fact]
    public void Money_RejectsPrecisionBeyondCurrencyMinorUnits()
    {
        Assert.Throws<ArgumentException>(() => Money.Create(1000.50m, "JPY"));
        Assert.Throws<ArgumentException>(() => Money.Create(100.505m, "INR"));
    }

    [Fact]
    public void Money_FromMinorUnits_RoundTrips()
    {
        Assert.Equal(100.50m, Money.FromMinorUnits(10050, "INR").Amount);
        Assert.Equal(1000m, Money.FromMinorUnits(1000, "JPY").Amount);
    }

    [Fact]
    public void Money_RejectsNegativeAmountAndUnsupportedCurrency()
    {
        Assert.Throws<ArgumentException>(() => Money.Create(-1, "INR"));
        Assert.Throws<ArgumentException>(() => Money.Create(1, "XYZ"));
    }
}
