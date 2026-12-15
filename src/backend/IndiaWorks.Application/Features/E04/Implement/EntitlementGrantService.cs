using System.Threading;
using System.Threading.Tasks;
using System.Text.Json;
using System.Text.Json.Serialization;
using IndiaWorks.Application.Features.E04;
using IndiaWorks.Domain.E04;

namespace IndiaWorks.Application.Features.E04.Implement;

/// <summary>
/// Service for granting entitlements from add-on purchases.
/// </summary>
public sealed class EntitlementGrantService : IEntitlementGrantService
{
    private readonly IEntitlementUsageEventRepository _usageEventRepository;

    public EntitlementGrantService(IEntitlementUsageEventRepository usageEventRepository)
    {
        _usageEventRepository = usageEventRepository;
    }

    public Task<bool> GrantEntitlementsFromMetadataAsync(
        Guid inboxId,
        string metadata,
        CancellationToken cancellationToken = default)
    {
        // Parse metadata to validate the add-on purchase details
        try
        {
            using JsonDocument doc = JsonDocument.Parse(metadata);
            JsonElement root = doc.RootElement;

            if (!root.TryGetProperty("AddOnType", out JsonElement addOnTypeProp) ||
                !root.TryGetProperty("Quantity", out JsonElement quantityProp) ||
                !root.TryGetProperty("OrganisationId", out JsonElement organisationIdProp))
            {
                return Task.FromResult(false);
            }

            string? addOnTypeStr = addOnTypeProp.GetString();
            if (string.IsNullOrWhiteSpace(addOnTypeStr))
            {
                return Task.FromResult(false);
            }

            // Validate AddOnType against the enum
            if (!Enum.TryParse<AddOnType>(addOnTypeStr, true, out var addOnType))
            {
                return Task.FromResult(false);
            }

            int quantity = quantityProp.GetInt32();
            if (quantity <= 0)
            {
                return Task.FromResult(false);
            }

            string? organisationIdStr = organisationIdProp.GetString();
            if (string.IsNullOrWhiteSpace(organisationIdStr))
            {
                return Task.FromResult(false);
            }

            Guid organisationId;
            if (!Guid.TryParse(organisationIdStr, out organisationId) || organisationId == Guid.Empty)
            {
                return Task.FromResult(false);
            }

            // Map AddOnType to entitlement definition code
            string entitlementDefinitionCode = addOnType switch
            {
                AddOnType.Unlock => "CANDIDATE_UNLOCK",
                AddOnType.Reveal => "CONTACT_REVEALS",
                AddOnType.Promotion => "JOB_SLOTS",
                _ => throw new ArgumentOutOfRangeException(nameof(addOnType), addOnType, null)
            };

            // Create a negative usage event to represent the granted entitlement
            var usageEvent = EntitlementUsageEvent.Create(
                organisationId,
                entitlementDefinitionCode,
                Guid.Empty, // UserId: not tied to a specific user for add-on grants
                -quantity, // Negative quantity to represent granting entitlement
                $"addon-grant-{inboxId}-{addOnType}-{quantity}" // Idempotency key
            );

            // Check if we have already granted this entitlement (idempotency)
            if (_usageEventRepository.ExistsByIdempotencyKeyAsync(usageEvent.IdempotencyKey, cancellationToken).GetAwaiter().GetResult())
            {
                // Already granted, return success without doing anything.
                return Task.FromResult(true);
            }

            // Save the usage event
            _usageEventRepository.AddAsync(usageEvent, cancellationToken);
            // Note: We assume the repository's AddAsync does not throw and we don't wait for SaveChanges here.
            // The caller (ReceivePaymentWebhookHandler) will call SaveChanges on the unit of work.
            // We assume that the usage event repository is part of the same unit of work and will be saved when the inbox repository saves changes.
            // If not, we may need to call SaveChanges on the usage event repository as well.
            // For now, we rely on the unit of work pattern.

            return Task.FromResult(true);
        }
        catch (JsonException)
        {
            // Invalid JSON
            return Task.FromResult(false);
        }
        catch (ArgumentOutOfRangeException)
        {
            // Unknown AddOnType
            return Task.FromResult(false);
        }
    }
}