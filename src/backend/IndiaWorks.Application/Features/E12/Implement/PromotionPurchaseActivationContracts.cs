using System;
using IndiaWorks.Domain.E12;

namespace IndiaWorks.Application.Features.E12.Implement;

public sealed record PromotionPurchaseActivationRequest(
    Guid OrganisationId,
    Guid JobPostingId,
    Guid PromotionProductId,
    Guid CallerUserId,
    DateTime? StartDateUtc = null);

public sealed record JobPromotionDto(
    Guid Id,
    Guid JobPostingId,
    Guid PromotionProductId,
    DateTime StartDate,
    DateTime EndDate,
    PromotionStatus Status);

public sealed record PromotionPurchaseActivationResult(
    bool IsSuccess,
    JobPromotionDto? Promotion,
    string? ErrorCode = null,
    string? ErrorMessage = null,
    double BoostAmount = 0.0,
    double Cap = 0.0)
{
    public static PromotionPurchaseActivationResult Success(JobPromotionDto promotion, double boostAmount = 0.0, double cap = 0.0) =>
        new(true, promotion, null, null, boostAmount, cap);

    public static PromotionPurchaseActivationResult Failure(string errorCode, string errorMessage) =>
        new(false, null, errorCode, errorMessage);
}
