using IndiaWorks.Domain.E04;
using IndiaWorks.Application.Features.E04.Implement;

namespace IndiaWorks.Application.Features.E04.Create;

public record PaymentLinkCreation(bool Success, string? LinkId = null, string? Url = null, string? ErrorCode = null, bool Ambiguous = false);
public record CapturedCheckoutPayment(bool Captured, string? PaymentId = null, DateTime? PaidAt = null, bool TerminalUnpaid = false);
public enum CheckoutCancellationState
{
    Unconfirmed,
    Open,
    Cancelled,
    Expired,
    PaymentPending,
    ProviderUnavailable,
}
public record CheckoutClaim(PaymentCheckout? Checkout, bool Created, string? ErrorCode = null);
public record SubscriptionCheckoutResult(bool Success, Guid? CheckoutId = null, string? CheckoutUrl = null, string? ErrorCode = null, string? Message = null, string? ProviderSessionId = null);
public interface ISubscriptionCheckoutStore
{
    Task<CheckoutClaim> ClaimAsync(Guid organisationId, SubscriptionPlanVersion version, CancellationToken ct);
    Task<PaymentCheckout?> GetAsync(Guid checkoutId, CancellationToken ct);
    Task SaveCreationAsync(Guid checkoutId, PaymentLinkCreation result, CancellationToken ct);
    Task<bool> CloseUnpaidAsync(Guid checkoutId, CancellationToken ct, bool cancelled = false);
    Task<bool> ActivateAsync(Guid checkoutId, string paymentId, DateTime paidAt, CancellationToken ct);
}
public interface ICheckoutPaymentProvider
{
    Task<PaymentLinkCreation> CreateAsync(PaymentCheckout checkout, CancellationToken ct);
    Task<CapturedCheckoutPayment> VerifyCapturedAsync(PaymentCheckout checkout, CancellationToken ct);
    Task<CheckoutCancellationState> CancelUnpaidAsync(PaymentCheckout checkout, CancellationToken ct);
    bool VerifyWebhook(string payload, string signature);
}
/// <summary>Only a server quote and independently verified capture can activate a paid period.</summary>
public sealed class SubscriptionCheckoutService(ISubscriptionPlanRepository plans, ISubscriptionCheckoutStore store, ICheckoutPaymentProvider provider)
{
    public async Task<SubscriptionCheckoutResult> StartAsync(Guid organisationId, Guid planId, CancellationToken ct)
    {
        var plan = await plans.GetByIdAsync(planId, ct);
        var version = plan?.Versions.Where(v => v.Interval == BillingInterval.Monthly).OrderByDescending(v => v.CreatedAt).FirstOrDefault();
        if (plan is not { IsActive: true } || version?.Amount is not > 0 || version.Currency != "INR")
            return new(false, ErrorCode: "PRICE_NOT_CONFIGURED", Message: "This plan is not available for checkout.");
        var claim = await store.ClaimAsync(organisationId, version, ct);
        if (claim.Checkout is null) return new(false, ErrorCode: claim.ErrorCode ?? "CHECKOUT_UNAVAILABLE");
        var checkout = claim.Checkout;
        if (!claim.Created && checkout.Status == "Open" && checkout.ExpiresAt <= DateTime.UtcNow)
        {
            var prior = await provider.VerifyCapturedAsync(checkout, ct);
            if (prior.Captured && prior.PaymentId is not null && prior.PaidAt.HasValue)
            {
                var activated = await store.ActivateAsync(checkout.Id, prior.PaymentId, prior.PaidAt.Value, ct);
                return activated
                    ? new(false, checkout.Id, ErrorCode: "PAYMENT_ALREADY_CAPTURED", Message: "Payment was confirmed. Refresh billing to view your plan.")
                    : new(false, checkout.Id, ErrorCode: "PAYMENT_ACTIVATION_FAILED", Message: "Payment is being reconciled.");
            }
            if (!prior.TerminalUnpaid || !await store.CloseUnpaidAsync(checkout.Id, ct))
                return new(false, checkout.Id, ErrorCode: "CHECKOUT_RECONCILIATION_REQUIRED");
            claim = await store.ClaimAsync(organisationId, version, ct);
            if (claim.Checkout is null) return new(false, ErrorCode: claim.ErrorCode ?? "CHECKOUT_UNAVAILABLE");
            checkout = claim.Checkout;
        }
        if (checkout.PlanVersionId != version.Id) return new(false, checkout.Id, ErrorCode: "CHECKOUT_ACTIVE_FOR_OTHER_PLAN");
        if (!claim.Created)
            return checkout.Status == "Open" && checkout.ExpiresAt > DateTime.UtcNow ? new(true, checkout.Id, checkout.CheckoutUrl, ProviderSessionId: checkout.ProviderLinkId) : new(false, checkout.Id, ErrorCode: "CHECKOUT_RECONCILIATION_REQUIRED", Message: "An earlier checkout is being reconciled. Please contact support.");
        var result = await provider.CreateAsync(checkout, ct);
        await store.SaveCreationAsync(checkout.Id, result, ct);
        return result.Success ? new(true, checkout.Id, result.Url, ProviderSessionId: result.LinkId) : new(false, checkout.Id, ErrorCode: result.ErrorCode ?? "CHECKOUT_FAILED", Message: "Checkout is unavailable. Please try again later.");
    }
    public async Task<SubscriptionCheckoutResult> ConfirmAsync(Guid organisationId, Guid checkoutId, CancellationToken ct)
    {
        var checkout = await store.GetAsync(checkoutId, ct);
        if (checkout is null || checkout.OrganisationId != organisationId) return new(false, ErrorCode: "FORBIDDEN");
        if (checkout.Status == "Paid") return new(true, checkout.Id, Message: "Paid plan active.");
        if (checkout.Status != "Open") return new(false, ErrorCode: "CHECKOUT_UNAVAILABLE");
        var payment = await provider.VerifyCapturedAsync(checkout, ct);
        if (!payment.Captured || payment.PaymentId is null || payment.PaidAt is null) return new(false, checkout.Id, ErrorCode: "PAYMENT_NOT_CAPTURED", Message: "Payment has not been confirmed yet.");
        var activated = await store.ActivateAsync(checkout.Id, payment.PaymentId, payment.PaidAt.Value, ct);
        return new(activated, checkout.Id, ErrorCode: activated ? null : "PAYMENT_ACTIVATION_FAILED", Message: activated ? "Paid plan active." : "Payment is being reconciled.");
    }

    public async Task<SubscriptionCheckoutResult> CancelAsync(Guid organisationId, Guid checkoutId, CancellationToken ct)
    {
        if (organisationId == Guid.Empty || checkoutId == Guid.Empty)
            return new(false, ErrorCode: "VALIDATION_FAILED", Message: "A checkout and organisation are required.");

        var checkout = await store.GetAsync(checkoutId, ct);
        if (checkout is null || checkout.OrganisationId != organisationId)
            return new(false, ErrorCode: "FORBIDDEN", Message: "This checkout is unavailable.");
        if (checkout.Status is "Cancelled" or "Expired")
            return new(true, checkout.Id, Message: "The checkout is closed.");
        if (checkout.Status == "Paid")
            return new(false, checkout.Id, ErrorCode: "PAYMENT_ALREADY_CAPTURED", Message: "This checkout has been paid.");
        if (checkout.Status != "Open")
            return new(false, checkout.Id, ErrorCode: "CHECKOUT_RECONCILIATION_REQUIRED",
                Message: "The checkout is still being reconciled.");

        var state = await provider.CancelUnpaidAsync(checkout, ct);
        if (state is CheckoutCancellationState.Cancelled or CheckoutCancellationState.Expired)
        {
            var closed = await store.CloseUnpaidAsync(checkout.Id, ct, cancelled: state == CheckoutCancellationState.Cancelled);
            if (closed) return new(true, checkout.Id, Message: "The checkout is closed.");
        }

        return state switch
        {
            CheckoutCancellationState.PaymentPending => new(false, checkout.Id, ErrorCode: "CHECKOUT_PAYMENT_PENDING",
                Message: "A payment is linked to this checkout. Check payment status before trying again."),
            CheckoutCancellationState.ProviderUnavailable => new(false, checkout.Id, ErrorCode: "PAYMENT_PROVIDER_NOT_CONFIGURED",
                Message: "Checkout cancellation is unavailable."),
            _ => new(false, checkout.Id, ErrorCode: "CHECKOUT_CANCELLATION_UNCONFIRMED",
                Message: "Cancellation has not been confirmed. Check again before starting another checkout."),
        };
    }
}
