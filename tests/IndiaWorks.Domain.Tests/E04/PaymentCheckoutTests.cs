using IndiaWorks.Domain.E04;
namespace IndiaWorks.Domain.Tests.E04;
public sealed class PaymentCheckoutTests
{
    [Fact]
    public void ARedirectDoesNotGrantPaymentAndCaptureIsIdempotent()
    {
        var checkout = PaymentCheckout.Create(Guid.NewGuid(), Guid.NewGuid(), 99, "INR", DateTime.UtcNow);
        checkout.Open("plink_synthetic", "https://rzp.io/rzp/synthetic");
        Assert.Equal("Open", checkout.Status); Assert.Null(checkout.PaidAt);
        Assert.True(checkout.MarkPaid("pay_synthetic", DateTime.UtcNow));
        Assert.False(checkout.MarkPaid("pay_synthetic", DateTime.UtcNow));
    }
    [Theory]
    [InlineData("https://example.invalid/checkout")]
    [InlineData("http://rzp.io/checkout")]
    public void RejectsUnexpectedCheckoutLocations(string url)
    {
        var checkout = PaymentCheckout.Create(Guid.NewGuid(), Guid.NewGuid(), 99, "INR", DateTime.UtcNow);
        Assert.Throws<ArgumentException>(() => checkout.Open("plink_synthetic", url));
    }
    [Fact]
    public void AmbiguousCreationCannotBePaidWithoutReconciliation()
    {
        var checkout = PaymentCheckout.Create(Guid.NewGuid(), Guid.NewGuid(), 99, "INR", DateTime.UtcNow);
        checkout.CreationFailed("CHECKOUT_CREATE_UNKNOWN", true);
        Assert.Equal("Unknown", checkout.Status);
        Assert.Throws<InvalidOperationException>(() => checkout.MarkPaid("pay_synthetic", DateTime.UtcNow));
    }
}
