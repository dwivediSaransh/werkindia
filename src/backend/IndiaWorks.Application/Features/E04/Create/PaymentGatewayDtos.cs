using System;
using IndiaWorks.Application.Features.E04.Implement;

namespace IndiaWorks.Application.Features.E04.Create.Dtos
{
    /// <summary>
    /// Request to create a checkout session.
    /// </summary>
    public class CreateCheckoutSessionRequest
    {
        public Guid OrganisationId { get; set; }
        public Guid SubscriptionId { get; set; }
        public string? SuccessUrl { get; set; }
        public string? CancelUrl { get; set; }
        public string? Metadata { get; set; }
    }

    /// <summary>
    /// Result of creating a checkout session.
    /// </summary>
    public class CreateCheckoutSessionResult
    {
        public string CheckoutUrl { get; set; } = string.Empty;
        public string SessionId { get; set; } = string.Empty;
        public string ProviderSessionId { get; set; } = string.Empty;
        public bool Success { get; set; }
        public string ErrorCode { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
    }

    /// <summary>
    /// Request to cancel a checkout session.
    /// </summary>
    public class CancelCheckoutSessionRequest
    {
        /// <summary>Organisation resolved from the authorised caller's billing context.</summary>
        public Guid OrganisationId { get; set; }
        public string SessionId { get; set; } = string.Empty;
        public string? Reason { get; set; }
    }

    /// <summary>
    /// Result of canceling a checkout session.
    /// </summary>
    public class CancelCheckoutSessionResult
    {
        public bool Success { get; set; }
        public string ErrorCode { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
    }

    /// <summary>
    /// Request to verify a webhook from a payment provider.
    /// </summary>
    public class VerifyWebhookRequest
    {
        public string Provider { get; set; } = string.Empty;
        public string WebhookId { get; set; } = string.Empty;
        public string Payload { get; set; } = string.Empty;
        public string Signature { get; set; } = string.Empty;
    }

    /// <summary>
    /// Result of verifying a webhook.
    /// </summary>
    public class VerifyWebhookResult
    {
        public bool Verified { get; set; }
        public string ErrorCode { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public bool IsDuplicate { get; set; }
    }

    /// <summary>
    /// Request to create a payment for an add-on purchase.
    /// </summary>
    public class CreateAddOnPaymentRequest
    {
        /// <summary>
        /// Type of add-on credit to purchase.
        /// </summary>
        public AddOnType AddOnType { get; set; }

        /// <summary>
        /// Number of credits to purchase.
        /// </summary>
        public int Quantity { get; set; }

        /// <summary>
        /// Organisation ID purchasing the add-on.
        /// </summary>
        public Guid OrganisationId { get; set; }

        /// <summary>
        /// Optional currency (defaults to system configuration).
        /// </summary>
        public string? Currency { get; set; }

        /// <summary>
        /// Idempotency key to prevent duplicate payments.
        /// </summary>
        public string IdempotencyKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// Result of creating a payment for an add-on purchase.
    /// </summary>
    public class CreateAddOnPaymentResult
    {
        /// <summary>
        /// Whether the request was successful.
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// The payment provider (e.g., "stripe", "razorpay").
        /// </summary>
        public string Provider { get; set; } = string.Empty;

        /// <summary>
        /// The provider-specific event or session ID (e.g., Stripe PaymentIntent ID).
        /// </summary>
        public string ProviderEventId { get; set; } = string.Empty;

        /// <summary>
        /// URL to redirect the user to complete the payment.
        /// </summary>
        public string? RedirectUrl { get; set; }

        /// <summary>
        /// Error code if the request failed.
        /// </>
        public string? ErrorCode { get; set; }

        /// <summary>
        /// Error message if the request failed.
        /// </summary>
        public string? ErrorMessage { get; set; }
    }
}
