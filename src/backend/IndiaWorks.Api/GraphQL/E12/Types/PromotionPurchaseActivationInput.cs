using System;

namespace IndiaWorks.Api.GraphQL.E12.Types;

public sealed record PromotionPurchaseActivationInput(
    Guid OrganisationId,
    Guid JobPostingId,
    Guid PromotionProductId,
    DateTime? StartDateUtc = null,
    DateTime? StartsAt = null,
    Guid? CallerUserId = null,
    int? DurationHours = null,
    string? PaymentMode = "ENTITLEMENT",
    string? IdempotencyKey = null);