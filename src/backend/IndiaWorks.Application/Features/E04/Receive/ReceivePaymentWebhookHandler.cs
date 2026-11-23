using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E04.Create;
using IndiaWorks.Application.Features.E04.Create.Dtos;
using IndiaWorks.Domain.E04;
using IndiaWorks.Application.Features.E04.Implement;
using System.Text.Json;

namespace IndiaWorks.Application.Features.E04.Receive;

/// <summary>
/// Handler for receiving and processing payment webhooks with idempotency.
/// </summary>
public sealed class ReceivePaymentWebhookHandler
{
    private readonly IBillingWebhookInboxRepository _inboxRepository;
    private readonly IPaymentGateway _paymentGateway;
    private readonly IEntitlementGrantService _entitlementGrantService;

    public ReceivePaymentWebhookHandler(
        IBillingWebhookInboxRepository inboxRepository,
        IPaymentGateway paymentGateway,
        IEntitlementGrantService? entitlementGrantService = null)
    {
        _inboxRepository = inboxRepository;
        _paymentGateway = paymentGateway;
        _entitlementGrantService = entitlementGrantService!;
    }
    public async Task<ReceivePaymentWebhookResult> HandleAsync(
        ReceivePaymentWebhookRequest request,
        CancellationToken cancellationToken = default)
    {
        // Try to find an existing inbox by provider and providerEventId
        var existingInbox = await _inboxRepository.GetByProviderAndEventIdAsync(
            request.Provider,
            request.ProviderEventId,
            cancellationToken);

        bool isExisting = existingInbox != null;
        BillingWebhookInbox inboxToUse = existingInbox!;

        // If we found an existing inbox that is already processed, return duplicate.
        if (isExisting && (existingInbox!.ProcessStatus == "Processed" || existingInbox.EventType != "AddOnPurchase"))
        {
            return ReceivePaymentWebhookResult.Duplicate(existingInbox!.Id);
        }

        // Verify webhook signature through payment gateway adapter
        var verifyResult = await _paymentGateway.VerifyWebhookAsync(
            new VerifyWebhookRequest
            {
                Provider = request.Provider!,
                WebhookId = request.ProviderEventId!,
                Payload = request.Payload,
                Signature = request.Signature!
            },
            cancellationToken);

        if (!verifyResult.Verified)
        {
            // Signature verification failed: update existing inbox or create a new failed one.
            if (isExisting)
            {
                existingInbox!.MarkFailed($"Signature verification failed: {verifyResult.ErrorMessage}");
                await _inboxRepository.SaveChangesAsync(cancellationToken);
            }
            else
            {
                var failedInbox = BillingWebhookInbox.Create(
                    provider: request.Provider,
                    providerEventId: request.ProviderEventId,
                    eventType: request.EventType,
                    signatureVerified: false,
                    payloadHash: ComputeSha256Hash(request.Payload ?? string.Empty),
                    metadata: null,
                    providerOccurredAt: request.ProviderOccurredAt);
                failedInbox.MarkFailed($"Signature verification failed: {verifyResult.ErrorMessage}");
                await _inboxRepository.AddAsync(failedInbox, cancellationToken);
                await _inboxRepository.SaveChangesAsync(cancellationToken);
            }

            return ReceivePaymentWebhookResult.Failure(verifyResult.ErrorCode, verifyResult.ErrorMessage);
        }

        // Signature verified: update existing inbox or create a new one.
        if (isExisting)
        {
            // Update the existing inbox with the correct payloadHash and signature verification status.
            existingInbox!.UpdatePayloadHash(ComputeSha256Hash(request.Payload ?? string.Empty));
            // Note: We do not change the Metadata here; it should be preserved from the purchase request.
            // We also do not change the ProviderOccurredAt; we keep the original.
            // However, we can update the ProviderOccurredAt if we have it from the request? The domain model allows it.
            // We'll leave it as is for now.
            // We do not change the ProcessStatus yet; we will mark as processed after granting entitlements.
            await _inboxRepository.SaveChangesAsync(cancellationToken);
            inboxToUse = existingInbox!;
        }
        else
        {
            // Create a new inbox record with signature verified.
            inboxToUse = BillingWebhookInbox.Create(
                provider: request.Provider,
                providerEventId: request.ProviderEventId,
                eventType: request.EventType,
                signatureVerified: true,
                payloadHash: ComputeSha256Hash(request.Payload ?? string.Empty),
                metadata: null, // Metadata will be set later if we have it from a purchase request? Actually, for add-on purchases, metadata is set in the purchase handler.
                providerOccurredAt: request.ProviderOccurredAt);
            await _inboxRepository.AddAsync(inboxToUse, cancellationToken);
            await _inboxRepository.SaveChangesAsync(cancellationToken);
        }

        // Process the webhook: if metadata is present, grant entitlements from the webhook metadata.
        // Note: For add-on purchases, the metadata is set in the PurchaseAddOnHandler and stored in the inbox.
        if (!string.IsNullOrWhiteSpace(inboxToUse.Metadata))
        {
            try
            {
                // Deserialize metadata to extract add-on purchase details
                // Expected format: { "AddOnType": "...", "Quantity": ..., "OrganisationId": "..." }
                using var doc = JsonDocument.Parse(inboxToUse.Metadata);
                var root = doc.RootElement;

                if (root.TryGetProperty("AddOnType", out var addOnTypeProp) &&
                    root.TryGetProperty("Quantity", out var quantityProp) &&
                    root.TryGetProperty("OrganisationId", out var organisationIdProp))
                {
                    var addOnType = addOnTypeProp.GetString();
                    var quantity = quantityProp.GetInt32();
                    var organisationId = organisationIdProp.GetString();

                    // TODO: Validate addOnType, quantity, organisationId as needed

                    // Grant entitlements based on the metadata
                    await _entitlementGrantService.GrantEntitlementsFromMetadataAsync(
                        inboxToUse.Id,
                        inboxToUse.Metadata,
                        cancellationToken);
                }
            }
            catch (JsonException)
            {
                // Log invalid metadata but do not fail the webhook processing
                // In a real implementation, you would log this error
            }
        }

        // Mark the inbox as processed
        inboxToUse.MarkProcessed();
        await _inboxRepository.SaveChangesAsync(cancellationToken);

        return ReceivePaymentWebhookResult.Accepted(inboxToUse.Id);
    }

    private static string ComputeSha256Hash(string input)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var bytes = System.Text.Encoding.UTF8.GetBytes(input);
        var hash = sha256.ComputeHash(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}

/// <summary>
/// Request to receive a payment webhook.
/// </summary>
public sealed class ReceivePaymentWebhookRequest
{
    public string Provider { get; set; } = string.Empty;
    public string ProviderEventId { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public string Signature { get; set; } = string.Empty;
    public DateTime? ProviderOccurredAt { get; set; }
}

/// <summary>
/// Result of receiving a payment webhook.
/// </summary>
public sealed class ReceivePaymentWebhookResult
{
    public bool Success { get; private set; }
    public Guid? InboxId { get; private set; }
    public bool IsDuplicate { get; private set; }
    public string? ErrorCode { get; private set; }
    public string? ErrorMessage { get; private set; }

    private ReceivePaymentWebhookResult() { }

    public static ReceivePaymentWebhookResult Accepted(Guid inboxId) => new()
    {
        Success = true,
        InboxId = inboxId
    };

    public static ReceivePaymentWebhookResult Duplicate(Guid inboxId) => new()
    {
        Success = true,
        InboxId = inboxId,
        IsDuplicate = true
    };

    public static ReceivePaymentWebhookResult Failure(string errorCode, string errorMessage) => new()
    {
        Success = false,
        ErrorCode = errorCode,
        ErrorMessage = errorMessage
    };
}

/// <summary>
/// Repository interface for BillingWebhookInbox.
/// </summary>
public interface IBillingWebhookInboxRepository
{
    Task<BillingWebhookInbox?> GetByProviderAndEventIdAsync(
        string provider,
        string providerEventId,
        CancellationToken cancellationToken = default);

    Task AddAsync(BillingWebhookInbox inbox, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
