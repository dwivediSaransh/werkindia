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
        services.AddScoped<GetMyCandidateProfileService>();
        services.AddScoped<UpdateCandidateBasicsAndPreferencesService>();
        services.AddScoped<UpdateCandidateStructuredCollectionsService>();
        services.AddScoped<UpdateCandidateCredentialsAssetsAndPrivacyService>();
        services.AddScoped<JobSearchProjectorService>();
        services.AddScoped<RebuildJobSearchProjectionsHandler>();
        services.AddSingleton<JobSearchInputParser>();
        services.AddScoped<IndiaWorks.Application.Features.E09.Implement.SavedJobService>();
        services.AddScoped<IndiaWorks.Application.Features.E09.Implement.JobLinkService>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.IJobContactPolicyService, IndiaWorks.Application.Features.E08.Implement.JobContactPolicyService>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.JobContactPolicyService>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.ICandidateContactEventService, IndiaWorks.Application.Features.E08.Implement.CandidateContactEventService>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.CandidateContactEventService>();
        services.AddScoped<IndiaWorks.Application.Features.E07.Implement.CandidateJobEligibilityService>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.IJobApplicationReadinessService, IndiaWorks.Application.Features.E08.Implement.JobApplicationReadinessService>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.JobApplicationReadinessService>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.IApplyToJobService, IndiaWorks.Application.Features.E08.Implement.ApplyToJobService>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.ApplyToJobService>();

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
