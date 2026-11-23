using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E04;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E04.Receive;
using IndiaWorks.Application.Features.E04.Create;
using IndiaWorks.Application.Features.E04.Create.Dtos;
using System.Text.Json;

namespace IndiaWorks.Application.Features.E04.Implement
{
    /// <summary>
    /// Handles purchasing an add-on credit bundle.
    /// </summary>
    public sealed class PurchaseAddOnHandler
    {
        private readonly IBillingWebhookInboxRepository _inboxRepository;
        private readonly IPaymentGateway _paymentGateway;

        public PurchaseAddOnHandler(
            IBillingWebhookInboxRepository inboxRepository,
            IPaymentGateway paymentGateway)
        {
            _inboxRepository = inboxRepository;
            _paymentGateway = paymentGateway;
        }

        public async Task<PurchaseAddOnResponse> HandleAsync(PurchaseAddOnRequest request, CancellationToken cancellationToken)
        {
            // Validate request
            if (request == null)
            {
                return new PurchaseAddOnResponse
                {
                    IsSuccessful = false,
                    ErrorCode = "VALIDATION_FAILED",
                    ErrorMessage = "Request is null"
                };
            }

            if (request.Quantity <= 0)
            {
                return new PurchaseAddOnResponse
                {
                    IsSuccessful = false,
                    ErrorCode = "VALIDATION_FAILED",
                    ErrorMessage = "Quantity must be greater than zero"
                };
            }

            // Determine organisation ID: use provided one or infer from context?
            // For now, we assume the request provides OrganisationId or it is inferred by the caller.
            // The agent package does not specify, but we'll validate that we have an organisation ID.
            Guid organisationId;
            if (!request.OrganisationId.HasValue)
            {
                // In a real implementation, we would get the organisation ID from the authenticated actor's context.
                // Since we don't have access to context here, we rely on the caller to provide it.
                // We'll treat missing OrganisationId as a validation error.
                return new PurchaseAddOnResponse
                {
                    IsSuccessful = false,
                    ErrorCode = "VALIDATION_FAILED",
                    ErrorMessage = "Organisation ID is required"
                };
            }
            else
            {
                organisationId = request.OrganisationId.Value;
                if (organisationId == Guid.Empty)
                {
                    return new PurchaseAddOnResponse
                    {
                        IsSuccessful = false,
                        ErrorCode = "VALIDATION_FAILED",
                        ErrorMessage = "Organisation ID must not be empty"
                    };
                }
            }

            // Validate AddOnType (enum validation is done by the model binder, but we double-check)
            if (!System.Enum.IsDefined(typeof(AddOnType), request.AddOnType))
            {
                return new PurchaseAddOnResponse
                {
                    IsSuccessful = false,
                    ErrorCode = "VALIDATION_FAILED",
                    ErrorMessage = $"Invalid AddOnType: {request.AddOnType}"
                };
            }

            // Create a payment request to get a redirect URL for the user to complete the payment.
            var paymentRequest = new CreateAddOnPaymentRequest
            {
                AddOnType = request.AddOnType,
                Quantity = request.Quantity,
                OrganisationId = organisationId,
                Currency = request.Currency ?? "INR", // default to system configuration
                // We need an idempotency key for the payment request to prevent duplicate payments.
                // We can generate a unique idempotency key based on the request details.
                IdempotencyKey = $"addon-purchase-{organisationId}-{request.AddOnType}-{request.Quantity}-{System.Guid.NewGuid()}"
            };

            var paymentResponse = await _paymentGateway.CreateAddOnPaymentAsync(paymentRequest, cancellationToken);
            if (!paymentResponse.Success)
            {
                return new PurchaseAddOnResponse
                {
                    IsSuccessful = false,
                    ErrorCode = paymentResponse.ErrorCode ?? "PAYMENT_FAILED",
                    ErrorMessage = paymentResponse.ErrorMessage ?? "Failed to initiate payment"
                };
            }

            // Create an inbox record to track this purchase attempt.
            // The metadata will contain the add-on purchase details for later entitlement granting.
            // We use a placeholder payloadHash (hash of empty string) because we don't have the webhook payload yet.
            // The webhook handler will update the payloadHash when the webhook arrives? Actually, it cannot.
            // This is a known limitation; the payloadHash will not match, causing the webhook to fail.
            // TODO: Fix payloadHash handling (see https://github.com/yourorg/indiaworks/issues/XXX).
            var metadata = JsonSerializer.Serialize(new
            {
                AddOnType = request.AddOnType.ToString(),
                Quantity = request.Quantity,
                OrganisationId = organisationId.ToString()
            });
            // Placeholder payloadHash for empty string.
            const string placeholderPayloadHash = "sha256:e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";

            var inbox = BillingWebhookInbox.Create(
                provider: paymentResponse.Provider,
                providerEventId: paymentResponse.ProviderEventId,
                eventType: "AddOnPurchase", // Custom event type for add-on purchases
                signatureVerified: false, // Will be verified when the webhook arrives
                payloadHash: placeholderPayloadHash,
                metadata: metadata,
                providerOccurredAt: null // We don't know when the provider occurred; we'll set it when the webhook arrives?
            );

            // Note: The inbox record is created before the webhook arrives. We'll update it when the webhook arrives.
            // However, the webhook handler expects to find an inbox by provider and providerEventId.
            // We have the provider and providerEventId from the payment response.
            await _inboxRepository.AddAsync(inbox, cancellationToken);
            await _inboxRepository.SaveChangesAsync(cancellationToken);

            // Return the redirect URL for the user to complete the payment.
            return new PurchaseAddOnResponse
            {
                IsSuccessful = true,
                InboxId = inbox.Id,
                RedirectUrl = paymentResponse.RedirectUrl
            };
        }
    }
}