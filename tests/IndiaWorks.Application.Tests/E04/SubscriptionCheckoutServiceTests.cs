using IndiaWorks.Application.Features.E04.Create;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Domain.E04;
namespace IndiaWorks.Application.Tests.E04;
public sealed class SubscriptionCheckoutServiceTests
{
    private sealed class Plans : ISubscriptionPlanRepository
    {
        public readonly SubscriptionPlan Plan = SubscriptionPlan.Create("STARTER", "Starter");
        public Plans() { Plan.AddVersion(BillingInterval.Monthly, "INR", 99m); }
        public Task<SubscriptionPlan?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult<SubscriptionPlan?>(Plan);
        public Task<SubscriptionPlan?> GetByCodeAsync(string code, CancellationToken ct = default) => Task.FromResult<SubscriptionPlan?>(Plan);
        public Task<IReadOnlyList<SubscriptionPlan>> GetActivePlansAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<SubscriptionPlan>>([Plan]);
    }
    private sealed class Store(PaymentCheckout checkout, bool activationSucceeds = true) : ISubscriptionCheckoutStore
    {
        public int Activations; public int Expirations;
        public Task<PaymentCheckout?> GetAsync(Guid id, CancellationToken ct) => Task.FromResult<PaymentCheckout?>(checkout);
        public Task<CheckoutClaim> ClaimAsync(Guid org, SubscriptionPlanVersion version, CancellationToken ct) => Task.FromResult(new CheckoutClaim(checkout, false));
        public Task SaveCreationAsync(Guid id, PaymentLinkCreation result, CancellationToken ct) => Task.CompletedTask;
        public Task CloseUnpaidAsync(Guid id, CancellationToken ct) { Expirations++; checkout.CloseUnpaid(); return Task.CompletedTask; }
        public Task<bool> ActivateAsync(Guid id, string paymentId, DateTime paidAt, CancellationToken ct) { Activations++; return Task.FromResult(activationSucceeds); }
    }
    private sealed class Provider(bool captured) : ICheckoutPaymentProvider
    {
        public int Creations;
        public Task<PaymentLinkCreation> CreateAsync(PaymentCheckout checkout, CancellationToken ct) { Creations++; return Task.FromResult(new PaymentLinkCreation(true, "plink_test", "https://rzp.io/rzp/test")); }
        public Task<CapturedCheckoutPayment> VerifyCapturedAsync(PaymentCheckout checkout, CancellationToken ct) => Task.FromResult(new CapturedCheckoutPayment(captured, captured ? "pay_test" : null, captured ? checkout.CreatedAt.AddMinutes(5) : null));
        public bool VerifyWebhook(string body, string signature) => false;
    }
    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task ConfirmationRequiresIndependentCaptureBeforeAnyEntitlementWrite(bool captured)
    {
        var plans = new Plans(); var checkout = PaymentCheckout.Create(Guid.NewGuid(), plans.Plan.Versions.Single().Id, 99m, "INR", DateTime.UtcNow);
        checkout.Open("plink_test", "https://rzp.io/rzp/test"); var store = new Store(checkout); var provider = new Provider(captured);
        var result = await new SubscriptionCheckoutService(plans, store, provider).ConfirmAsync(checkout.OrganisationId, checkout.Id, default);
        Assert.Equal(captured, result.Success); Assert.Equal(captured ? 1 : 0, store.Activations); Assert.Equal(0, provider.Creations);
    }
    [Theory]
    [InlineData(false, true, "CHECKOUT_RECONCILIATION_REQUIRED")]
    [InlineData(true, true, "PAYMENT_ALREADY_CAPTURED")]
    [InlineData(true, false, "PAYMENT_ACTIVATION_FAILED")]
    public async Task ExpiredLocalCheckoutNeverCreatesAnotherPayableLinkWithoutReconciliation(
        bool captured, bool activationSucceeds, string expectedError)
    {
        var plans = new Plans(); var checkout = PaymentCheckout.Create(Guid.NewGuid(), plans.Plan.Versions.Single().Id, 99m, "INR", DateTime.UtcNow.AddHours(-2));
        checkout.Open("plink_test", "https://rzp.io/rzp/test");
        var store = new Store(checkout, activationSucceeds);
        var provider = new Provider(captured);
        var result = await new SubscriptionCheckoutService(plans, store, provider).StartAsync(checkout.OrganisationId, plans.Plan.Id, default);
        Assert.False(result.Success);
        Assert.Equal(expectedError, result.ErrorCode);
        Assert.Equal(checkout.Id, result.CheckoutId);
        Assert.Equal(0, provider.Creations);
        Assert.Equal(0, store.Expirations);
        Assert.Equal(captured ? 1 : 0, store.Activations);
    }
    [Fact]
    public async Task AnotherOrganisationCannotConfirmSomeoneElsesCheckout()
    {
        var plans = new Plans(); var checkout = PaymentCheckout.Create(Guid.NewGuid(), plans.Plan.Versions.Single().Id, 99m, "INR", DateTime.UtcNow);
        checkout.Open("plink_test", "https://rzp.io/rzp/test"); var store = new Store(checkout); var provider = new Provider(true);
        var result = await new SubscriptionCheckoutService(plans, store, provider).ConfirmAsync(Guid.NewGuid(), checkout.Id, default);
        Assert.Equal("FORBIDDEN", result.ErrorCode); Assert.Equal(0, store.Activations);
    }
}
