using System;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E14.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E12;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E12.Implement;

/// <summary>
/// Service to validate and activate job promotions.
/// Checks caller organisation membership, job eligibility and publication status,
/// promotion product validity, active promotion exclusivity, and organisation entitlement/credits.
/// </summary>
public sealed class PromotionPurchaseActivationService(
    IOrganisationMembershipRepository membershipRepository,
    IJobPostingRepository jobPostingRepository,
    IPromotionProductRepository promotionProductRepository,
    IJobPromotionRepository jobPromotionRepository,
    EntitlementEvaluator? entitlementEvaluator = null,
    IEntitlementUsageEventRepository? entitlementUsageEventRepository = null,
    ILogger<PromotionPurchaseActivationService>? logger = null,
    IOperationalMetrics? metrics = null) : IPromotionPurchaseActivationService
{
    public const string PromotionEntitlementCode = "JOB_PROMOTIONS";

    public async Task<PromotionPurchaseActivationResult> PurchaseAndActivatePromotionAsync(
        PromotionPurchaseActivationRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Basic request validation
        if (request.OrganisationId == Guid.Empty)
        {
            logger?.LogWarning("Promotion purchase rejected: OrganisationId is empty.");
            return PromotionPurchaseActivationResult.Failure(
                PromotionErrorCodes.ValidationFailed,
                "OrganisationId must not be empty.");
        }

        if (request.JobPostingId == Guid.Empty)
        {
            logger?.LogWarning("Promotion purchase rejected: JobPostingId is empty.");
            return PromotionPurchaseActivationResult.Failure(
                PromotionErrorCodes.ValidationFailed,
                "JobPostingId must not be empty.");
        }

        if (request.PromotionProductId == Guid.Empty)
        {
            logger?.LogWarning("Promotion purchase rejected: PromotionProductId is empty.");
            return PromotionPurchaseActivationResult.Failure(
                PromotionErrorCodes.ValidationFailed,
                "PromotionProductId must not be empty.");
        }

        if (request.CallerUserId == Guid.Empty)
        {
            logger?.LogWarning("Promotion purchase rejected: CallerUserId is empty.");
            return PromotionPurchaseActivationResult.Failure(
                PromotionErrorCodes.ValidationFailed,
                "CallerUserId must not be empty.");
        }

        // 2. Authorize caller membership and job management role
        var membership = await membershipRepository.GetAsync(
            request.OrganisationId,
            request.CallerUserId,
            cancellationToken);

        if (membership is null || membership.Status != MembershipStatus.Active)
        {
            logger?.LogWarning(
                "Promotion purchase rejected: active membership required for organisation {OrgId} by user {UserId}",
                request.OrganisationId,
                request.CallerUserId);
            return PromotionPurchaseActivationResult.Failure(
                PromotionErrorCodes.Forbidden,
                "Active organisation membership is required.");
        }

        if (!membership.CanManageJobs())
        {
            logger?.LogWarning(
                "Promotion purchase rejected: user {UserId} lacks permission to manage jobs for organisation {OrgId}",
                request.CallerUserId,
                request.OrganisationId);
            return PromotionPurchaseActivationResult.Failure(
                PromotionErrorCodes.Forbidden,
                "Caller does not have permission to manage jobs for this organisation.");
        }

        // 3. Validate Job Posting
        var job = await jobPostingRepository.GetByIdAsync(request.JobPostingId, cancellationToken);
        if (job is null)
        {
            logger?.LogWarning("Promotion purchase rejected: JobPosting {JobId} not found.", request.JobPostingId);
            return PromotionPurchaseActivationResult.Failure(
                PromotionErrorCodes.ValidationFailed,
                "Job posting not found.");
        }

        if (job.OrganisationId != request.OrganisationId)
        {
            logger?.LogWarning(
                "Promotion purchase rejected: JobPosting {JobId} belongs to org {JobOrgId}, caller specified {OrgId}",
                request.JobPostingId,
                job.OrganisationId,
                request.OrganisationId);
            return PromotionPurchaseActivationResult.Failure(
                PromotionErrorCodes.Forbidden,
                "Job posting belongs to another organisation.");
        }

        if (job.Status != DraftStatus.Published)
        {
            logger?.LogWarning(
                "Promotion purchase rejected: JobPosting {JobId} is not published (current status: {Status})",
                request.JobPostingId,
                job.Status);
            return PromotionPurchaseActivationResult.Failure(
                PromotionErrorCodes.JobNotPromotable,
                $"Job posting is not published (current status: {job.Status}).");
        }

        var now = DateTime.UtcNow;
        if (job.ExpiresAt.HasValue && job.ExpiresAt.Value <= now)
        {
            logger?.LogWarning(
                "Promotion purchase rejected: JobPosting {JobId} has expired at {ExpiresAt}",
                request.JobPostingId,
                job.ExpiresAt.Value);
            return PromotionPurchaseActivationResult.Failure(
                PromotionErrorCodes.JobNotPromotable,
                "Job posting has expired.");
        }

        // 4. Validate Promotion Product
        var product = await promotionProductRepository.GetByIdAsync(request.PromotionProductId, cancellationToken);
        if (product is null)
        {
            logger?.LogWarning(
                "Promotion purchase rejected: PromotionProduct {ProductId} not found.",
                request.PromotionProductId);
            return PromotionPurchaseActivationResult.Failure(
                PromotionErrorCodes.ValidationFailed,
                "Promotion product not found.");
        }

        if (product.Status != PromotionStatus.Active)
        {
            logger?.LogWarning(
                "Promotion purchase rejected: PromotionProduct {ProductId} is not active ({Status}).",
                request.PromotionProductId,
                product.Status);
            return PromotionPurchaseActivationResult.Failure(
                PromotionErrorCodes.ValidationFailed,
                "Promotion product is not active.");
        }

        if (product.StartDate.HasValue && product.StartDate.Value > now)
        {
            logger?.LogWarning(
                "Promotion purchase rejected: PromotionProduct {ProductId} is not yet available.",
                request.PromotionProductId);
            return PromotionPurchaseActivationResult.Failure(
                PromotionErrorCodes.ValidationFailed,
                "Promotion product is not yet active.");
        }

        if (product.EndDate.HasValue && product.EndDate.Value < now)
        {
            logger?.LogWarning(
                "Promotion purchase rejected: PromotionProduct {ProductId} has expired.",
                request.PromotionProductId);
            return PromotionPurchaseActivationResult.Failure(
                PromotionErrorCodes.ValidationFailed,
                "Promotion product has expired.");
        }

        // 5. Exclusivity check: No existing active promotion on the job posting
        var existingPromotion = await jobPromotionRepository.GetActivePromotionByJobPostingIdAsync(
            request.JobPostingId,
            cancellationToken);

        if (existingPromotion is not null &&
            existingPromotion.Status == PromotionStatus.Active &&
            existingPromotion.EndDate >= now)
        {
            logger?.LogWarning(
                "Promotion purchase rejected: JobPosting {JobId} already has an active promotion {PromotionId}.",
                request.JobPostingId,
                existingPromotion.Id);
            return PromotionPurchaseActivationResult.Failure(
                PromotionErrorCodes.ValidationFailed,
                "Job posting already has an active promotion.");
        }

        // 6. Entitlement / credit evaluation
        if (entitlementEvaluator is not null)
        {
            var evalResult = await entitlementEvaluator.EvaluateAsync(
                new EvaluateEntitlementRequest(request.OrganisationId, PromotionEntitlementCode),
                cancellationToken);

            if (!evalResult.IsSuccess)
            {
                logger?.LogWarning(
                    "Promotion entitlement denied for organisation {OrgId}: {ErrorCode} - {ErrorMessage}",
                    request.OrganisationId,
                    evalResult.ErrorCode,
                    evalResult.ErrorMessage);
                return PromotionPurchaseActivationResult.Failure(
                    PromotionErrorCodes.PromotionCreditExhausted,
                    evalResult.ErrorMessage ?? "Organisation promotion entitlement evaluation failed.");
            }

            if (evalResult.Decision == "DENY")
            {
                logger?.LogWarning(
                    "Promotion entitlement denied for organisation {OrgId}: Decision is DENY.",
                    request.OrganisationId);
                return PromotionPurchaseActivationResult.Failure(
                    PromotionErrorCodes.PromotionCreditExhausted,
                    "Organisation has no remaining promotion credits or entitlement is denied.");
            }

            if (product.CreditCost > 0 && evalResult.Remaining < product.CreditCost)
            {
                logger?.LogWarning(
                    "Promotion credit exhausted for organisation {OrgId}: remaining {Remaining}, required {Required}",
                    request.OrganisationId,
                    evalResult.Remaining,
                    product.CreditCost);
                return PromotionPurchaseActivationResult.Failure(
                    PromotionErrorCodes.PromotionCreditExhausted,
                    "Insufficient promotion credits for this product.");
            }

            if (entitlementUsageEventRepository is not null && product.CreditCost > 0)
            {
                var usageEvent = EntitlementUsageEvent.Create(
                    organisationId: request.OrganisationId,
                    entitlementDefinitionCode: PromotionEntitlementCode,
                    planVersionId: Guid.Empty,
                    quantity: product.CreditCost,
                    idempotencyKey: $"{request.JobPostingId}:{request.PromotionProductId}:{DateTime.UtcNow.Ticks}");

                await entitlementUsageEventRepository.AddAsync(usageEvent, cancellationToken);
            }
        }

        // 7. Schedule & Activate Promotion
        var startDate = request.StartDateUtc ?? DateTime.UtcNow;
        var endDate = startDate.AddDays(product.Duration);

        var promotion = JobPromotion.Create(
            jobPostingId: request.JobPostingId,
            promotionProductId: request.PromotionProductId,
            startDate: startDate,
            endDate: endDate,
            status: PromotionStatus.Active);

        await jobPromotionRepository.AddAsync(promotion, cancellationToken);
        await jobPromotionRepository.SaveChangesAsync(cancellationToken);

        metrics?.RecordPromotionActive();

        logger?.LogInformation(
            "Promotion {PromotionId} successfully activated for JobPosting {JobId} in organisation {OrgId}",
            promotion.Id,
            request.JobPostingId,
            request.OrganisationId);

        var dto = new JobPromotionDto(
            Id: promotion.Id,
            JobPostingId: promotion.JobPostingId,
            PromotionProductId: promotion.PromotionProductId,
            StartDate: promotion.StartDate,
            EndDate: promotion.EndDate,
            Status: promotion.Status);

        return PromotionPurchaseActivationResult.Success(dto, boostAmount: product.BoundedMaxBoost, cap: product.BoundedMaxBoost);
    }
}
