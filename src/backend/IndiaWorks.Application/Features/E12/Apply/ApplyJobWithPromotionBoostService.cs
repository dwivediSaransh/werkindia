using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Application.Features.E08.Implement;
using IndiaWorks.Application.Features.E11.Implement;
using IndiaWorks.Application.Features.E12.Apply;
using IndiaWorks.Application.Features.E12.Implement;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;
using IndiaWorks.Domain.E08;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace IndiaWorks.Application.Features.E12.Apply;

/// <summary>
/// Service to apply for a job with promotion boost consideration.
/// </summary>
public sealed class ApplyJobWithPromotionBoostService : IApplyJobWithPromotionBoostService
{
    private readonly ICandidateApplicationRepository _applicationRepository;
    private readonly IJobPostingRepository _jobPostingRepository;
    private readonly ICandidateProfileRepository _candidateProfileRepository;
    private readonly IJobApplicationReadinessService _readinessService;
    private readonly JobRelevanceScoringService _relevanceService;
    private readonly JobSearchProjectorService _projectorService;
    private readonly IPromotionPurchaseActivationService _promotionService;
    private readonly IPromotionProductRepository _promotionProductRepository;
    private readonly IOrganisationRepository _organisationRepository;
    private readonly ILogger<ApplyJobWithPromotionBoostService> _logger;

    public ApplyJobWithPromotionBoostService(
        ICandidateApplicationRepository applicationRepository,
        IJobPostingRepository jobPostingRepository,
        ICandidateProfileRepository candidateProfileRepository,
        IJobApplicationReadinessService readinessService,
        JobRelevanceScoringService relevanceService,
        JobSearchProjectorService projectorService,
        IPromotionPurchaseActivationService promotionService,
        IPromotionProductRepository promotionProductRepository,
        IOrganisationRepository organisationRepository,
        ILogger<ApplyJobWithPromotionBoostService> logger)
    {
        _applicationRepository = applicationRepository ?? throw new ArgumentNullException(nameof(applicationRepository));
        _jobPostingRepository = jobPostingRepository ?? throw new ArgumentNullException(nameof(jobPostingRepository));
        _candidateProfileRepository = candidateProfileRepository ?? throw new ArgumentNullException(nameof(candidateProfileRepository));
        _readinessService = readinessService ?? throw new ArgumentNullException(nameof(readinessService));
        _relevanceService = relevanceService ?? throw new ArgumentNullException(nameof(relevanceService));
        _projectorService = projectorService ?? throw new ArgumentNullException(nameof(projectorService));
        _promotionService = promotionService ?? throw new ArgumentNullException(nameof(promotionService));
        _promotionProductRepository = promotionProductRepository ?? throw new ArgumentNullException(nameof(promotionProductRepository));
        _organisationRepository = organisationRepository ?? throw new ArgumentNullException(nameof(organisationRepository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<ApplyJobWithPromotionBoostResult> PrepareAsync(ApplyJobWithPromotionBoostRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));

        // 1. Basic request validation
        if (request.OrganisationId == Guid.Empty)
        {
            return new ApplyJobWithPromotionBoostResult(
                Success: false,
                ErrorCode: "VALIDATION_FAILED",
                ErrorMessage: "OrganisationId must not be empty.",
                OrganisationId: request.OrganisationId);
        }

        if (request.CandidateProfileId == Guid.Empty)
        {
            return new ApplyJobWithPromotionBoostResult(
                Success: false,
                ErrorCode: "VALIDATION_FAILED",
                ErrorMessage: "CandidateProfileId must not be empty.",
                OrganisationId: request.OrganisationId);
        }

        if (request.JobPostingId == Guid.Empty)
        {
            return new ApplyJobWithPromotionBoostResult(
                Success: false,
                ErrorCode: "VALIDATION_FAILED",
                ErrorMessage: "JobPostingId must not be empty.",
                OrganisationId: request.OrganisationId);
        }

        // 2. Use the readiness service to check job open, candidate exists, no duplicate application, etc.
        var readinessRequest = new PrepareJobApplicationRequest(
            request.CandidateProfileId,
            request.JobPostingId,
            request.ScreeningAnswers); // Note: screening answers are not used in prepare flow? We'll pass them anyway.

        var readinessResult = await _readinessService.PrepareAsync(readinessRequest, ct);

        if (!readinessResult.IsReady)
        {
            // If blocked due to hard requirements, we do not apply promotion boost.
            return new ApplyJobWithPromotionBoostResult(
                Success: false,
                ErrorCode: readinessResult.ErrorCode,
                ErrorMessage: readinessResult.ErrorMessage,
                IsEligible: false,
                HardGateFailures: readinessResult.HardBlocks,
                Warnings: readinessResult.Warnings,
                MissingFields: readinessResult.MissingFields,
                RequiredJustInTimeFields: readinessResult.RequiredJustInTimeFields,
                JobTitle: readinessResult.JobTitle,
                OrganisationId: readinessResult.OrganisationId);
        }

        // 3. If ready, we then check eligibility and relevance.
        // We already have the eligibility from the readiness service? The readiness service uses the CandidateJobEligibilityService.
        // But we need the relevance score from the JobRelevanceScoringService.
        // We need to get the job search projection for the job posting.

        // Get the job posting
        var job = await _jobPostingRepository.GetByIdAsync(request.JobPostingId, ct);
        if (job == null)
        {
            return new ApplyJobWithPromotionBoostResult(
                Success: false,
                ErrorCode: "JOB_NOT_FOUND",
                ErrorMessage: $"Job posting not found for ID: {request.JobPostingId}",
                OrganisationId: request.OrganisationId);
        }

        // Get the organisation name for the projector
        var organisation = await _organisationRepository.GetByIdAsync(job.OrganisationId, ct);
        if (organisation == null)
        {
            return new ApplyJobWithPromotionBoostResult(
                Success: false,
                ErrorCode: "ORGANISATION_NOT_FOUND",
                ErrorMessage: $"Organisation not found for ID: {job.OrganisationId}",
                OrganisationId: request.OrganisationId);
        }

        // Project the job to a search projection
        var projectionResult = await _projectorService.ProjectJobByIdAsync(
            request.JobPostingId,
            organisation.LegalName ?? string.Empty,
            organisation.VerificationStatus == VerificationStatus.Verified,
            true, // directEmployer
            ct);

        if (!projectionResult.IsSuccess)
        {
            return new ApplyJobWithPromotionBoostResult(
                Success: false,
                ErrorCode: "JOB_PROJECTION_FAILED",
                ErrorMessage: $"Failed to project job posting {request.JobPostingId}: {projectionResult.ErrorMessage}",
                OrganisationId: request.OrganisationId);
        }

        var readModel = projectionResult.Projection;
        if (readModel == null)
        {
            return new ApplyJobWithPromotionBoostResult(
                Success: false,
                ErrorCode: "JOB_PROJECTION_FAILED",
                ErrorMessage: $"Failed to project job posting {request.JobPostingId}: Projection result is null",
                OrganisationId: request.OrganisationId);
        }
        var jobProjection = JobSearchProjection.Create(
            jobPostingId: readModel.Id,
            organisationId: readModel.OrganisationId,
            organisationName: readModel.OrganisationName,
            title: readModel.Title,
            engagementMode: readModel.EngagementMode,
            workMode: readModel.WorkMode,
            urgency: readModel.Urgency,
            isOrganisationVerified: readModel.IsOrganisationVerified,
            directEmployer: readModel.DirectEmployer,
            sourceType: readModel.SourceType,
            organisationIndustryCode: null,
            employerSector: null,
            employeeBand: null,
            descriptionSnippet: readModel.DescriptionSnippet,
            roleId: readModel.RoleId,
            roleName: readModel.RoleName,
            jobFamilyId: null,
            jobFamilyName: null,
            specialisationId: readModel.SpecialisationId,
            specialisationName: readModel.SpecialisationName,
            workContext: null,
            shiftType: readModel.ShiftType,
            minExperienceMonths: readModel.MinExperienceMonths,
            maxExperienceMonths: readModel.MaxExperienceMonths,
            fresherFriendly: readModel.FresherFriendly,
            minEducationLevelCode: null,
            courseCode: readModel.CourseCode,
            minSalary: readModel.MinSalary,
            maxSalary: readModel.MaxSalary,
            payFrequency: readModel.PayFrequency,
            currency: readModel.Currency,
            hasBonus: readModel.HasBonus,
            hasIncentive: readModel.HasIncentive,
            primaryGeographyId: readModel.PrimaryGeographyId,
            primaryCity: readModel.PrimaryCity,
            primaryState: readModel.PrimaryState,
            latitude: null,
            longitude: null,
            vacancyCount: null,
            hasImmediateCall: readModel.HasImmediateCall,
            hasWhatsAppContact: readModel.HasWhatsAppContact,
            status: DraftStatus.Published,
            postedAt: readModel.PostedAt,
            expiresAt: null);

        // Score the relevance
        var relevanceRequest = new JobRelevanceScoringRequest(
            request.CandidateProfileId,
            jobProjection);

        var relevanceResult = await _relevanceService.ScoreAsync(relevanceRequest, ct);

        if (!relevanceResult.IsSuccess)
        {
            return new ApplyJobWithPromotionBoostResult(
                Success: false,
                ErrorCode: relevanceResult.ErrorCode,
                ErrorMessage: relevanceResult.ErrorMessage,
                OrganisationId: request.OrganisationId);
        }

        // 4. Check promotion product availability (not activation) to get boost amount and cap
        bool promotionApplied = false;
        string? promotionAppliedReason = null;
        double promotionBoostAmount = 0.0;
        double promotionCap = 0.0;

        if (request.PromotionProductId.HasValue)
        {
            var promotionProduct = await _promotionProductRepository.GetByIdAsync(request.PromotionProductId.Value, ct);
            if (promotionProduct != null)
            {
                promotionBoostAmount = promotionProduct.BoundedMaxBoost;
                promotionCap = promotionProduct.BoundedMaxBoost;
                promotionAppliedReason = $"Promotion product {request.PromotionProductId.Value} available";
            }
            else
            {
                promotionAppliedReason = $"Promotion product {request.PromotionProductId.Value} not found";
            }
        }

        // Apply the boost to the relevance score, but cap the boost per product.
        double boostToApply = Math.Min(promotionBoostAmount, promotionCap);
        double finalRelevanceScore = Math.Min((double)relevanceResult.Score + boostToApply, 100.0);

        return new ApplyJobWithPromotionBoostResult(
            Success: true,
            IsEligible: true,
            HardGateFailures: readinessResult.HardBlocks,
            Warnings: readinessResult.Warnings,
            MissingFields: readinessResult.MissingFields,
            RequiredJustInTimeFields: readinessResult.RequiredJustInTimeFields,
            PromotionApplied: promotionApplied,
            PromotionAppliedReason: promotionAppliedReason,
            PromotionBoostAmount: boostToApply,
            FinalRelevanceScore: finalRelevanceScore,
            JobTitle: readinessResult.JobTitle,
            OrganisationId: readinessResult.OrganisationId);
    }

    public async Task<ApplyJobWithPromotionBoostResult> ApplyAsync(ApplyJobWithPromotionBoostRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));

        // 1. Basic request validation
        if (request.OrganisationId == Guid.Empty)
        {
            return new ApplyJobWithPromotionBoostResult(
                Success: false,
                ErrorCode: "VALIDATION_FAILED",
                ErrorMessage: "OrganisationId must not be empty.",
                OrganisationId: request.OrganisationId);
        }

        if (request.CandidateProfileId == Guid.Empty)
        {
            return new ApplyJobWithPromotionBoostResult(
                Success: false,
                ErrorCode: "VALIDATION_FAILED",
                ErrorMessage: "CandidateProfileId must not be empty.",
                OrganisationId: request.OrganisationId);
        }

        if (request.JobPostingId == Guid.Empty)
        {
            return new ApplyJobWithPromotionBoostResult(
                Success: false,
                ErrorCode: "VALIDATION_FAILED",
                ErrorMessage: "JobPostingId must not be empty.",
                OrganisationId: request.OrganisationId);
        }

        // 2. Idempotency check: see if already applied
        var existing = await _applicationRepository.GetByCandidateAndJobAsync(request.CandidateProfileId, request.JobPostingId, ct);
        if (existing != null)
        {
            return new ApplyJobWithPromotionBoostResult(
                Success: true,
                IsApplied: false,
                IsDuplicate: true,
                ApplicationId: existing.Id,
                Status: existing.Status,
                OrganisationId: request.OrganisationId);
        }

        // 3. Recheck job open state immediately before apply
        var job = await _jobPostingRepository.GetByIdAsync(request.JobPostingId, ct);
        if (job == null || job.Status != DraftStatus.Published || (job.ExpiresAt.HasValue && job.ExpiresAt.Value <= DateTime.UtcNow))
        {
            return new ApplyJobWithPromotionBoostResult(
                Success: false,
                ErrorCode: "JOB_NOT_OPEN",
                ErrorMessage: "Job posting is not open for applications.",
                OrganisationId: request.OrganisationId);
        }

        // 4. Evaluate readiness and hard blocks
        var readinessRequest = new PrepareJobApplicationRequest(
            request.CandidateProfileId,
            request.JobPostingId,
            request.ScreeningAnswers);

        var readinessResult = await _readinessService.PrepareAsync(readinessRequest, ct);

        if (!readinessResult.IsReady)
        {
            return new ApplyJobWithPromotionBoostResult(
                Success: false,
                ErrorCode: readinessResult.ErrorCode,
                ErrorMessage: readinessResult.ErrorMessage,
                IsEligible: false,
                HardGateFailures: readinessResult.HardBlocks,
                Warnings: readinessResult.Warnings,
                MissingFields: readinessResult.MissingFields,
                RequiredJustInTimeFields: readinessResult.RequiredJustInTimeFields,
                JobTitle: readinessResult.JobTitle,
                OrganisationId: readinessResult.OrganisationId);
        }

        // 5. Get the job search projection for relevance scoring
        var organisation = await _organisationRepository.GetByIdAsync(job.OrganisationId, ct);
        if (organisation == null)
        {
            return new ApplyJobWithPromotionBoostResult(
                Success: false,
                ErrorCode: "ORGANISATION_NOT_FOUND",
                ErrorMessage: $"Organisation not found for ID: {job.OrganisationId}",
                OrganisationId: request.OrganisationId);
        }

        var projectionResult = await _projectorService.ProjectJobByIdAsync(
            request.JobPostingId,
            organisation.LegalName ?? string.Empty,
            organisation.VerificationStatus == VerificationStatus.Verified,
            true, // directEmployer
            ct);

        if (!projectionResult.IsSuccess)
        {
            return new ApplyJobWithPromotionBoostResult(
                Success: false,
                ErrorCode: "JOB_PROJECTION_FAILED",
                ErrorMessage: $"Failed to project job posting {request.JobPostingId}: {projectionResult.ErrorMessage}",
                OrganisationId: request.OrganisationId);
        }

        var readModel = projectionResult.Projection;
        if (readModel == null)
        {
            return new ApplyJobWithPromotionBoostResult(
                Success: false,
                ErrorCode: "JOB_PROJECTION_FAILED",
                ErrorMessage: $"Projected job model is null for job posting {request.JobPostingId}",
                OrganisationId: request.OrganisationId);
        }

        var jobProjection = JobSearchProjection.Create(
            jobPostingId: readModel.Id,
            organisationId: readModel.OrganisationId,
            organisationName: readModel.OrganisationName,
            title: readModel.Title,
            engagementMode: readModel.EngagementMode,
            workMode: readModel.WorkMode,
            urgency: readModel.Urgency,
            isOrganisationVerified: readModel.IsOrganisationVerified,
            directEmployer: readModel.DirectEmployer,
            sourceType: readModel.SourceType,
            organisationIndustryCode: null,
            employerSector: null,
            employeeBand: null,
            descriptionSnippet: readModel.DescriptionSnippet,
            roleId: readModel.RoleId,
            roleName: readModel.RoleName,
            jobFamilyId: null,
            jobFamilyName: null,
            specialisationId: readModel.SpecialisationId,
            specialisationName: readModel.SpecialisationName,
            workContext: null,
            shiftType: readModel.ShiftType,
            minExperienceMonths: readModel.MinExperienceMonths,
            maxExperienceMonths: readModel.MaxExperienceMonths,
            fresherFriendly: readModel.FresherFriendly,
            minEducationLevelCode: null,
            courseCode: readModel.CourseCode,
            minSalary: readModel.MinSalary,
            maxSalary: readModel.MaxSalary,
            payFrequency: readModel.PayFrequency,
            currency: readModel.Currency,
            hasBonus: readModel.HasBonus,
            hasIncentive: readModel.HasIncentive,
            primaryGeographyId: readModel.PrimaryGeographyId,
            primaryCity: readModel.PrimaryCity,
            primaryState: readModel.PrimaryState,
            latitude: null,
            longitude: null,
            vacancyCount: null,
            hasImmediateCall: readModel.HasImmediateCall,
            hasWhatsAppContact: readModel.HasWhatsAppContact,
            status: DraftStatus.Published,
            postedAt: readModel.PostedAt,
            expiresAt: null);

        // 6. Score the relevance
        var relevanceRequest = new JobRelevanceScoringRequest(
            request.CandidateProfileId,
            jobProjection);

        var relevanceResult = await _relevanceService.ScoreAsync(relevanceRequest, ct);

        if (!relevanceResult.IsSuccess)
        {
            return new ApplyJobWithPromotionBoostResult(
                Success: false,
                ErrorCode: relevanceResult.ErrorCode,
                ErrorMessage: relevanceResult.ErrorMessage,
                OrganisationId: request.OrganisationId);
        }

        // 7. Check promotion activation
        bool promotionApplied = false;
        string? promotionAppliedReason = null;
        double promotionBoostAmount = 0.0;
        double promotionCap = 0.0;

        if (request.PromotionProductId.HasValue)
        {
            var promotionRequest = new PromotionPurchaseActivationRequest(
                OrganisationId: request.OrganisationId,
                JobPostingId: request.JobPostingId,
                PromotionProductId: request.PromotionProductId.Value,
                CallerUserId: request.CallerUserId);

            var promotionResult = await _promotionService.PurchaseAndActivatePromotionAsync(promotionRequest, ct);

            if (promotionResult.IsSuccess)
            {
                promotionApplied = true;
                promotionAppliedReason = $"Promotion applied: {request.PromotionProductId.Value}";
                promotionBoostAmount = promotionResult.BoostAmount;
                promotionCap = promotionResult.Cap;
            }
        }

        // Apply the boost to the relevance score, but cap the boost per product.
        double boostToApply = Math.Min(promotionBoostAmount, promotionCap);
        double finalRelevanceScore = Math.Min((double)relevanceResult.Score + boostToApply, 100.0);

        // 8. Build application entity + snapshot + answers
        var candidate = await _candidateProfileRepository.GetByIdAsync(request.CandidateProfileId, ct);
        if (candidate == null)
        {
            return new ApplyJobWithPromotionBoostResult(
                Success: false,
                ErrorCode: "CANDIDATE_NOT_FOUND",
                ErrorMessage: $"Candidate profile not found for ID: {request.CandidateProfileId}",
                OrganisationId: request.OrganisationId);
        }

        var candidateJson = request.CandidateSnapshotJson ?? (candidate != null ? System.Text.Json.JsonSerializer.Serialize(new { candidate.Id, candidate.DisplayName }) : "{}");
        var jobJson = request.JobSnapshotJson ?? System.Text.Json.JsonSerializer.Serialize(new { job.Id, job.Title, job.OrganisationId, job.EngagementMode });

        var application = CandidateApplication.Create(
            request.CandidateProfileId,
            request.JobPostingId,
            request.Source ?? ApplicationSource.JobFeed);

        application.SetSnapshot(candidateJson, jobJson);

        if (request.ScreeningAnswers != null)
        {
            foreach (var ans in request.ScreeningAnswers)
            {
                var evalStatus = System.Enum.TryParse<AnswerEvaluationStatus>(ans.EvaluationStatus, true, out var status)
                    ? status
                    : AnswerEvaluationStatus.Pass;

                application.AddRequirementAnswer(
                    ApplicationRequirementType.Screening,
                    ans.RequirementKey,
                    ans.AnswerJson,
                    evalStatus);
            }
        }

        // 9. Persist atomically
        await _applicationRepository.AddAsync(application, ct);

        // 10. Return success
        return new ApplyJobWithPromotionBoostResult(
            Success: true,
            IsApplied: true,
            IsDuplicate: false,
            ApplicationId: application.Id,
            Status: application.Status,
            OrganisationId: request.OrganisationId,
            IsEligible: true,
            HardGateFailures: readinessResult.HardBlocks,
            Warnings: readinessResult.Warnings,
            MissingFields: readinessResult.MissingFields,
            RequiredJustInTimeFields: readinessResult.RequiredJustInTimeFields,
            PromotionApplied: promotionApplied,
            PromotionAppliedReason: promotionAppliedReason,
            PromotionBoostAmount: boostToApply,
            FinalRelevanceScore: finalRelevanceScore,
            JobTitle: readinessResult.JobTitle);
    }
}