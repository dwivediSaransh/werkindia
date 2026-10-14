using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.EntityFrameworkCore;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.Infrastructure.Persistence.Repositories;
using IndiaWorks.Infrastructure.Persistence.Repositories.E02;
using IndiaWorks.Infrastructure.Persistence.Repositories.E03;
using IndiaWorks.Infrastructure.Persistence.Repositories.E04;
using IndiaWorks.Infrastructure.Persistence.Repositories.E05;
using IndiaWorks.Infrastructure.Persistence.Repositories.E06;
using IndiaWorks.Application.Features.E01.Implement;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E03.Implement;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E04.Provision;
using IndiaWorks.Application.Features.E04.Receive;
using IndiaWorks.Application.Features.E04.Create;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E06.Implement;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Application.Features.E13.Add;
using IndiaWorks.Infrastructure.Payments.E04;
using IndiaWorks.Infrastructure.Persistence.Repositories.E07;
using IndiaWorks.Infrastructure.Persistence.Repositories.E13;

namespace IndiaWorks.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddIndiaWorksInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("IndiaWorksDb");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'IndiaWorksDb' is required for IndiaWorks infrastructure.");
        }

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString));

        // TimeProvider is the single clock abstraction; the profile query service uses it instead
        // of DateTime.UtcNow so consent expiry and completion scoring stay deterministic in tests.
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<IOtpChallengeRepository, OtpChallengeRepository>();
        services.AddScoped<IUserDeviceRepository, UserDeviceRepository>();
        services.AddScoped<IUserSessionRepository, UserSessionRepository>();
        services.AddScoped<IOrganisationRepository, EfOrganisationRepository>();
        services.AddScoped<IOrganisationMembershipRepository, EfOrganisationMembershipRepository>();
        services.AddScoped<IOrganisationInvitationRepository, EfOrganisationInvitationRepository>();
        services.AddScoped<ITaxonomyLookupRepository, EfTaxonomyLookupRepository>();
        services.AddScoped<IEntitlementEvaluatorRepository, EfEntitlementEvaluatorRepository>();
        services.AddScoped<IOrganisationCandidateUnlockRepository, EfOrganisationCandidateUnlockRepository>();
        services.AddScoped<IOrganisationCommercialAccessStateRepository, EfOrganisationCommercialAccessStateRepository>();
        services.AddScoped<ICandidatePaywallEventRepository, EfCandidatePaywallEventRepository>();
        services.AddScoped<IEntitlementUsageEventRepository, EfEntitlementUsageEventRepository>();
        services.AddScoped<IBillingWebhookInboxRepository, EfBillingWebhookInboxRepository>();
        services.AddScoped<IPaymentGateway, ConfiguredPaymentGateway>();
        services.AddScoped<ISubscriptionPlanRepository, EfSubscriptionPlanRepository>();
        services.AddScoped<IOrganisationSubscriptionRepository, EfOrganisationSubscriptionRepository>();
        services.AddScoped<IJobPostingRepository, EfJobPostingRepository>();
        services.AddScoped<IJobPostingRoleRepository, EfJobPostingRoleRepository>();
        services.AddScoped<IJobModerationReviewRepository, EfJobModerationReviewRepository>();
        services.AddScoped<IJobPublicationEventRepository, EfJobPublicationEventRepository>();
        services.AddScoped<IJobLocationRepository, EfJobLocationRepository>();
        services.AddScoped<ICompensationPackageRepository, EfCompensationPackageRepository>();
        services.AddScoped<IJobSkillRequirementRepository, EfJobSkillRequirementRepository>();
        services.AddScoped<IJobLanguageRequirementRepository, EfJobLanguageRequirementRepository>();
        services.AddScoped<IJobExperienceRequirementRepository, EfJobExperienceRequirementRepository>();
        services.AddScoped<IJobCredentialRequirementRepository, EfJobCredentialRequirementRepository>();
        services.AddScoped<IJobEducationRequirementRepository, EfJobEducationRequirementRepository>();
        services.AddScoped<ICandidateProfileQueryRepository, EfCandidateProfileQueryRepository>();
        services.AddScoped<ICandidateBasicsWriteRepository, EfCandidateBasicsWriteRepository>();
        services.AddScoped<ICandidateStructuredCollectionsWriteRepository, EfCandidateStructuredCollectionsWriteRepository>();
        services.AddScoped<ICandidateCredentialAssetPrivacyWriteRepository, EfCandidateCredentialAssetPrivacyWriteRepository>();
        services.AddScoped<IJobSearchProjectionRepository, EfJobSearchProjectionRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E09.Implement.ISavedJobRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E09.EfSavedJobRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E09.Implement.IJobLinkRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E09.EfJobLinkRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.IJobContactPolicyRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E08.EfJobContactPolicyRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.ICandidateApplicationRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E08.EfCandidateApplicationRepository>();

        return services;
    }
}
