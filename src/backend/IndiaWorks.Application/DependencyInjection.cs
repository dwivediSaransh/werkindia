using Microsoft.Extensions.DependencyInjection;
using IndiaWorks.Application.Features.E01.Create;
using IndiaWorks.Application.Features.E01.Implement;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E04.Create;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E04.Provision;
using IndiaWorks.Application.Features.E04.Receive;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E06.Implement;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Application.Features.E13.Add;
using IndiaWorks.Application.Features.E14.Implement;
using IndiaWorks.Application.Features.E16;
using IndiaWorks.Application.Features.E16.Implement;


namespace IndiaWorks.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddIndiaWorksApplication(this IServiceCollection services)
    {
        services.AddSingleton<IOtpSender, DevelopmentOtpSender>();
        services.AddSingleton<IOtpRateLimiter, InMemoryOtpRateLimiter>();
        services.AddSingleton<IOtpHasher, Sha256OtpHasher>();
        services.AddSingleton(ProviderServices.OtpSettings);
        services.AddScoped<IOtpPolicyService, OtpPolicyService>();
        services.AddScoped<RequestOtpUseCase>();
        services.AddScoped<VerifyOtpUseCase>();
        services.AddScoped<CompleteAuthUseCase>();
        services.AddSingleton(ProviderServices.JwtSettings);
        services.AddScoped<IJwtTokenService, JwtTokenService>();

        services.AddScoped<RefreshTokenRotationService>();
        services.AddScoped<PersonaResolutionService>();
        services.AddScoped<OrganisationCreationService>();
        services.AddScoped<OrganisationMemberInviteService>();
        services.AddScoped<OrganisationCommercialIdentityService>();
        services.AddScoped<EntitlementEvaluator>();
        services.AddScoped<EntitlementBalanceReader>();
        services.AddScoped<CandidateUnlockDecisionService>();
        services.AddScoped<SubscriptionReconciliationService>();
        services.AddScoped<ProvisionCandidateUnlockHandler>();
        services.AddScoped<ReceivePaymentWebhookHandler>();
        services.AddScoped<CreateCheckoutSessionHandler>();
        services.AddScoped<ChangePlanHandler>();
        services.AddScoped<CancelSubscriptionHandler>();
        services.AddScoped<CreateJobDraftService>();
        services.AddScoped<UpdateJobDraftService>();
        services.AddScoped<RoleTemplateDefaultRequirementService>();
        services.AddScoped<AddJobModerationReviewService>();
        services.AddScoped<RecordJobPublicationEventService>();
        services.AddScoped<GetJobPublicationHistoryService>();
        services.AddScoped<ValidateJobPublicationService>();
        services.AddScoped<JobLifecycleService>();
        services.AddScoped<JobPublicationWorkflow>();
        services.AddScoped<IndiaWorks.Application.Features.E09.Implement.EmployerApplicationEmailDispatcher>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.CandidateApplicationSubmissionService>();
        services.AddScoped<GetMyCandidateProfileService>();
        services.AddScoped<UpdateCandidateBasicsAndPreferencesService>();
        services.AddScoped<UpdateCandidateStructuredCollectionsService>();
        services.AddScoped<UpdateCandidateCredentialsAssetsAndPrivacyService>();
        services.AddScoped<JobSearchProjectorService>();
        services.AddScoped<RebuildJobSearchProjectionsHandler>();
        services.AddSingleton<JobSearchInputParser>();
        services.AddScoped<IndiaWorks.Application.Features.E09.Implement.SavedJobService>();
        services.AddScoped<IndiaWorks.Application.Features.E09.Implement.JobLinkService>();
        services.AddScoped<IndiaWorks.Application.Features.E09.Implement.JobAlertService>();
        services.AddScoped<IndiaWorks.Application.Features.E09.Implement.ICandidateBlockedEmployerProvider, IndiaWorks.Application.Features.E09.Implement.DefaultCandidateBlockedEmployerProvider>();
        services.AddScoped<IndiaWorks.Application.Features.E09.Implement.JobAlertEvaluationService>();
        services.AddSingleton<IndiaWorks.Application.Features.E09.Create.DevNotificationProvider>();
        services.AddSingleton<IndiaWorks.Application.Features.E09.Create.INotificationProvider>(sp => sp.GetRequiredService<IndiaWorks.Application.Features.E09.Create.DevNotificationProvider>());
        services.AddScoped<IndiaWorks.Application.Features.E09.Create.INotificationDispatcher, IndiaWorks.Application.Features.E09.Create.NotificationDispatcher>();
        services.AddScoped<IndiaWorks.Application.Features.E09.Implement.UnifiedNotificationDeliveryService>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.IJobContactPolicyService, IndiaWorks.Application.Features.E08.Implement.JobContactPolicyService>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.JobContactPolicyService>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.ICandidateContactEventService, IndiaWorks.Application.Features.E08.Implement.CandidateContactEventService>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.CandidateContactEventService>();
        services.AddScoped<IndiaWorks.Application.Features.E07.Implement.CandidateJobEligibilityService>();
        services.AddScoped<IndiaWorks.Application.Features.E07.Implement.JobRelevanceScoringService>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.IJobApplicationReadinessService, IndiaWorks.Application.Features.E08.Implement.JobApplicationReadinessService>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.JobApplicationReadinessService>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.IApplyToJobService, IndiaWorks.Application.Features.E08.Implement.ApplyToJobService>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.ApplyToJobService>();
        services.AddSingleton<IndiaWorks.Application.Features.E13.MarketplaceReport.IMarketplaceReportStore, IndiaWorks.Application.Features.E13.MarketplaceReport.InMemoryMarketplaceReportStore>();
        services.AddScoped<IndiaWorks.Application.Features.E13.MarketplaceReport.IMarketplaceReportWorkflowService, IndiaWorks.Application.Features.E13.MarketplaceReport.MarketplaceReportWorkflowService>();
        services.AddScoped<IndiaWorks.Application.Features.E13.MarketplaceReport.MarketplaceReportWorkflowService>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.IJobApplicantsQueryService, IndiaWorks.Application.Features.E10.Implement.JobApplicantsQueryService>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.JobApplicantsQueryService>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.ApplicantUnlockService>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.IRecruitingRelationshipStageService, IndiaWorks.Application.Features.E10.Implement.RecruitingRelationshipStageService>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.RecruitingRelationshipStageService>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.IRecruiterOwnerAssignmentService, IndiaWorks.Application.Features.E10.Implement.RecruiterOwnerAssignmentService>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.RecruiterOwnerAssignmentService>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.IEmployerCandidateNotesService, IndiaWorks.Application.Features.E10.Implement.EmployerCandidateNotesService>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.EmployerCandidateNotesService>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.IEmployerCandidateTagsService, IndiaWorks.Application.Features.E10.Implement.EmployerCandidateTagsService>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.EmployerCandidateTagsService>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.IInterviewSchedulingService, IndiaWorks.Application.Features.E10.Implement.InterviewSchedulingService>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.InterviewSchedulingService>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.IJobOfferLifecycleService, IndiaWorks.Application.Features.E10.Implement.JobOfferLifecycleService>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.JobOfferLifecycleService>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Synchronize.IApplicationCrmSynchronizationService, IndiaWorks.Application.Features.E10.Synchronize.ApplicationCrmSynchronizationService>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Synchronize.ApplicationCrmSynchronizationService>();
        services.AddScoped<IndiaWorks.Application.Features.E11.Implement.CandidateSearchService>();
        services.AddScoped<IndiaWorks.Application.Features.E11.Implement.CandidateSearchProjectorService>();
        services.AddScoped<IndiaWorks.Application.Features.E11.Implement.RebuildCandidateSearchProjectionsHandler>();
        services.AddSingleton<IndiaWorks.Application.Features.E11.Add.ICandidateSearchAuditRepository, IndiaWorks.Application.Features.E11.Add.InMemoryCandidateSearchAuditRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E11.Add.CandidateSearchEntitlementService>();
        services.AddScoped<IndiaWorks.Application.Features.E11.Implement.JobCandidateMatchesService>();

        services.AddScoped<IndiaWorks.Application.Features.E13.Implement.OrganisationCandidateBlockEnforcementService>();

        services.AddScoped<IndiaWorks.Application.Features.E13.Create.AdminAuthorizationPolicyAndAuditWrapper>();
        services.AddScoped<IndiaWorks.Application.Features.E13.Create.IAdminAuthorizationPolicy, IndiaWorks.Application.Features.E13.Create.AdminAuthorizationPolicy>();
        services.AddSingleton<IndiaWorks.Application.Features.E13.Create.IAdminAuditStore, IndiaWorks.Application.Features.E13.Create.InMemoryAdminAuditStore>();

        services.AddScoped<IndiaWorks.Application.Features.E13.Queue.JobModerationQueueService>();
        services.AddScoped<IndiaWorks.Application.Features.E13.Verification.OrganisationVerificationAdminService>();
        services.AddSingleton<IndiaWorks.Application.Features.E13.Add.IAbuseRateLimitStore, IndiaWorks.Application.Features.E13.Add.InMemoryAbuseRateLimitStore>();
        services.AddScoped<IndiaWorks.Application.Features.E13.Add.IAbuseRateLimitPolicy, IndiaWorks.Application.Features.E13.Add.AbuseRateLimitPolicy>();
        services.AddScoped<IndiaWorks.Application.Features.E13.Add.AbuseRateLimitPolicy>();
        services.AddScoped<IndiaWorks.Application.Features.E14.Implement.PaywallConversionAnalyticsService>();
        services.AddScoped<IAcquisitionIntakeService, AcquisitionIntakeService>();

        services.AddScoped<IndiaWorks.Domain.E11.CandidateContactRevealAccessService>();
        services.AddScoped<IndiaWorks.Application.Features.E12.Implement.IPromotionPurchaseActivationService, IndiaWorks.Application.Features.E12.Implement.PromotionPurchaseActivationService>();
        services.AddScoped<IndiaWorks.Application.Features.E12.Implement.PromotionPurchaseActivationService>();
        services.AddScoped<IndiaWorks.Application.Features.E14.Implement.EmployerFunnelAggregateService>();
        services.AddScoped<IndiaWorks.Application.Features.E12.Apply.IApplyJobWithPromotionBoostService, IndiaWorks.Application.Features.E12.Apply.ApplyJobWithPromotionBoostService>();
        services.AddScoped<IndiaWorks.Application.Features.E12.Apply.ApplyJobWithPromotionBoostService>();
        services.AddSingleton<IOperationalMetrics, OperationalMetricsService>();
        services.AddSingleton<IndiaWorks.Application.Features.E15.Implement.ISecretProvider, IndiaWorks.Application.Features.E15.Implement.EnvironmentSecretProvider>();
        services.AddSingleton<IndiaWorks.Application.Features.E15.Implement.IPiiProtector, IndiaWorks.Application.Features.E15.Implement.PiiProtector>();
        return services;
    }

    private static class ProviderServices
    {
        public static readonly OtpSettings OtpSettings = new();
        public static readonly JwtSettings JwtSettings = new(
            Issuer: "IndiaWorks",
            Audience: "IndiaWorks",
            AccessTokenSeconds: 900);
    }
}
