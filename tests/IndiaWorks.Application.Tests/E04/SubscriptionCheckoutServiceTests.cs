using IndiaWorks.Application.Features.E04.Create;
using IndiaWorks.Application.Features.E04.Create.Dtos;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Domain.E04;
using IndiaWorks.Infrastructure.Payments.E04;
using Microsoft.Extensions.Configuration;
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
        public int Activations;
        public int Expirations;
        public int Claims;
        public bool CloseSucceeds = true;
        public CheckoutClaim? Replacement;
        public Task<PaymentCheckout?> GetAsync(Guid id, CancellationToken ct) => Task.FromResult(id == checkout.Id ? checkout : null);
        public Task<CheckoutClaim> ClaimAsync(Guid org, SubscriptionPlanVersion version, CancellationToken ct)
        {
            Claims++;
            return Task.FromResult(Claims == 1 || Replacement is null ? new CheckoutClaim(checkout, false) : Replacement);
        }
        public Task SaveCreationAsync(Guid id, PaymentLinkCreation result, CancellationToken ct) => Task.CompletedTask;
        public Task<bool> CloseUnpaidAsync(Guid id, CancellationToken ct, bool cancelled = false)
        {
            if (!CloseSucceeds) return Task.FromResult(false);
            if (checkout.Status == "Open")
            {
                Expirations++;
                checkout.CloseUnpaid(cancelled);
            }
            return Task.FromResult(checkout.Status is "Cancelled" or "Expired");
        }
        public Task<bool> ActivateAsync(Guid id, string paymentId, DateTime paidAt, CancellationToken ct) { Activations++; return Task.FromResult(activationSucceeds); }
    }
    private sealed class Provider(bool captured, bool terminalUnpaid = false) : ICheckoutPaymentProvider
    {
        public int Creations;
        public int Cancellations;
        public CheckoutCancellationState CancellationState;
        public Task<PaymentLinkCreation> CreateAsync(PaymentCheckout checkout, CancellationToken ct) { Creations++; return Task.FromResult(new PaymentLinkCreation(true, "plink_test", "https://rzp.io/rzp/test")); }
        public Task<CapturedCheckoutPayment> VerifyCapturedAsync(PaymentCheckout checkout, CancellationToken ct) => Task.FromResult(new CapturedCheckoutPayment(captured, captured ? "pay_test" : null, captured ? checkout.CreatedAt.AddMinutes(5) : null, TerminalUnpaid: terminalUnpaid));
        public Task<CheckoutCancellationState> CancelUnpaidAsync(PaymentCheckout checkout, CancellationToken ct)
        {
            Cancellations++;
            return Task.FromResult(CancellationState);
        }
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
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AReplacementRequiresThePreviousCheckoutToBeClosed(bool closureSucceeds)
    {
        var plans = new Plans();
        var version = plans.Plan.Versions.Single();
        var organisationId = Guid.NewGuid();
        var previous = PaymentCheckout.Create(organisationId, version.Id, 99m, "INR", DateTime.UtcNow.AddHours(-2));
        previous.Open("plink_prior_fixture", "https://rzp.io/rzp/prior-fixture");
        var replacement = PaymentCheckout.Create(organisationId, version.Id, 99m, "INR", DateTime.UtcNow);
        var store = new Store(previous) { CloseSucceeds = closureSucceeds, Replacement = new(replacement, true) };
        var provider = new Provider(captured: false, terminalUnpaid: true);

        var result = await new SubscriptionCheckoutService(plans, store, provider)
            .StartAsync(organisationId, plans.Plan.Id, default);

        Assert.Equal(closureSucceeds, result.Success);
        Assert.Equal(closureSucceeds ? 2 : 1, store.Claims);
        Assert.Equal(closureSucceeds ? 1 : 0, provider.Creations);
        Assert.Equal(closureSucceeds ? "Expired" : "Open", previous.Status);
        Assert.Equal(closureSucceeds ? replacement.Id : previous.Id, result.CheckoutId);
        Assert.Equal(closureSucceeds ? null : "CHECKOUT_RECONCILIATION_REQUIRED", result.ErrorCode);
    }

    [Fact]
    public async Task AnotherOrganisationCannotConfirmSomeoneElsesCheckout()
    {
        var plans = new Plans(); var checkout = PaymentCheckout.Create(Guid.NewGuid(), plans.Plan.Versions.Single().Id, 99m, "INR", DateTime.UtcNow);
        checkout.Open("plink_test", "https://rzp.io/rzp/test"); var store = new Store(checkout); var provider = new Provider(true);
        var result = await new SubscriptionCheckoutService(plans, store, provider).ConfirmAsync(Guid.NewGuid(), checkout.Id, default);
        Assert.Equal("FORBIDDEN", result.ErrorCode); Assert.Equal(0, store.Activations);
    }

    [Fact]
    public async Task GatewayCancelsOnlyWithinTheOwningOrganisationAndOnlyAfterProviderConfirmation()
    {
        var plans = new Plans();
        var checkout = PaymentCheckout.Create(Guid.NewGuid(), plans.Plan.Versions.Single().Id, 99m, "INR", DateTime.UtcNow);
        checkout.Open("plink_test", "https://rzp.io/rzp/test");
        var store = new Store(checkout);
        var provider = new Provider(false);
        var gateway = new ConfiguredPaymentGateway(new ConfigurationBuilder().Build(),
            new SubscriptionCheckoutService(plans, store, provider));
        var request = new CancelCheckoutSessionRequest
        {
            SessionId = checkout.Id.ToString(),
            OrganisationId = Guid.NewGuid(),
        };

        Assert.Equal("FORBIDDEN", (await gateway.CancelCheckoutSessionAsync(request)).ErrorCode);
        Assert.Equal(0, provider.Cancellations);

        request.OrganisationId = checkout.OrganisationId;
        var ambiguous = await gateway.CancelCheckoutSessionAsync(request);
        Assert.Equal("CHECKOUT_CANCELLATION_UNCONFIRMED", ambiguous.ErrorCode);
        Assert.Equal("Open", checkout.Status);
        Assert.Equal(0, store.Expirations);

        provider.CancellationState = CheckoutCancellationState.Cancelled;
        var cancelled = await gateway.CancelCheckoutSessionAsync(request);
        var replayed = await gateway.CancelCheckoutSessionAsync(request);
        Assert.True(cancelled.Success);
        Assert.True(replayed.Success);
        Assert.Equal("Cancelled", checkout.Status);
        Assert.Equal(2, provider.Cancellations);
        Assert.Equal(1, store.Expirations);
        Assert.Equal(0, store.Activations);
    }

    [Fact]
    public async Task AProviderPaymentCollisionDoesNotCloseOrActivateTheCheckout()
    {
        var plans = new Plans();
        var checkout = PaymentCheckout.Create(Guid.NewGuid(), plans.Plan.Versions.Single().Id, 99m, "INR", DateTime.UtcNow);
        checkout.Open("plink_test", "https://rzp.io/rzp/test");
        var store = new Store(checkout);
        var provider = new Provider(true) { CancellationState = CheckoutCancellationState.PaymentPending };
        var service = new SubscriptionCheckoutService(plans, store, provider);

        var result = await service.CancelAsync(checkout.OrganisationId, checkout.Id, default);

        Assert.Equal("CHECKOUT_PAYMENT_PENDING", result.ErrorCode);
        Assert.Equal("Open", checkout.Status);
        Assert.Equal(0, store.Expirations);
        Assert.Equal(0, store.Activations);
    }
}
