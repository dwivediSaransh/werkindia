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
using IndiaWorks.Application.Features.E13.Implement;
using IndiaWorks.Application.Features.E16;
using IndiaWorks.Application.Features.E16.Markets;
using IndiaWorks.Application.Features.E16.Ports;
using IndiaWorks.Infrastructure.Payments.E04;
using IndiaWorks.Infrastructure.Persistence.Repositories.E07;
using IndiaWorks.Infrastructure.Persistence.Configurations.E11;
using IndiaWorks.Infrastructure.Persistence.Repositories.E13;
using IndiaWorks.Infrastructure.Persistence.Repositories.E16;
using IndiaWorks.Application.Features.E11.Implement;

using IndiaWorks.Domain.E11;
using IndiaWorks.Infrastructure.Persistence.Repositories.E11;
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
        services.AddScoped<IAccountRegistrationRepository, AccountRegistrationRepository>();
        services.AddScoped<IUserDeviceRepository, UserDeviceRepository>();
        services.AddScoped<IUserSessionRepository, UserSessionRepository>();
        services.AddScoped<IOrganisationRepository, EfOrganisationRepository>();
        services.AddScoped<IOrganisationMembershipRepository, EfOrganisationMembershipRepository>();
        services.AddScoped<IOrganisationInvitationRepository, EfOrganisationInvitationRepository>();
        services.AddScoped<EfTaxonomyLookupRepository>();
        services.AddScoped<ITaxonomyLookupRepository>(provider => provider.GetRequiredService<EfTaxonomyLookupRepository>());
        services.AddScoped<IJobDraftRequirementReferences>(provider => provider.GetRequiredService<EfTaxonomyLookupRepository>());
        services.AddSingleton<INationalOccupationCatalogue, NationalOccupationCatalogue>();
        services.AddScoped<IEntitlementEvaluatorRepository, EfEntitlementEvaluatorRepository>();
        services.AddScoped<IEntitlementBalanceRepository, EfEntitlementEvaluatorRepository>();
        services.AddScoped<IOrganisationCandidateUnlockRepository, EfOrganisationCandidateUnlockRepository>();
        services.AddScoped<IOrganisationCommercialAccessStateRepository, EfOrganisationCommercialAccessStateRepository>();
        services.AddScoped<ICandidatePaywallEventRepository, EfCandidatePaywallEventRepository>();
        services.AddScoped<IEntitlementUsageEventRepository, EfEntitlementUsageEventRepository>();
        services.AddScoped<IBillingWebhookInboxRepository, EfBillingWebhookInboxRepository>();
        services.AddScoped<IPaymentGateway, ConfiguredPaymentGateway>();
        services.AddScoped<IndiaWorks.Application.Features.E04.Create.ISubscriptionCheckoutStore, EfSubscriptionCheckoutStore>();
        services.AddScoped<IndiaWorks.Application.Features.E04.Create.SubscriptionCheckoutService>();
        services.AddScoped<IndiaWorks.Application.Features.E13.Create.IAdminAuditStore, IndiaWorks.Infrastructure.Persistence.Repositories.E13.EfAdminAuditStore>();
        services.AddScoped<ISubscriptionPlanRepository, EfSubscriptionPlanRepository>();
        services.AddScoped<IOrganisationSubscriptionRepository, EfOrganisationSubscriptionRepository>();
        services.AddScoped<EfJobPostingRepository>();
        services.AddScoped<IJobPostingRepository>(provider => provider.GetRequiredService<EfJobPostingRepository>());
        services.AddScoped<IJobDraftRequirementStore>(provider => provider.GetRequiredService<EfJobPostingRepository>());
        services.AddScoped<IJobPostingRoleRepository, EfJobPostingRoleRepository>();
        services.AddSingleton(_ => new ReviewedRoleTemplateCatalog(configuration));
        services.AddScoped<IRoleTemplateTaxonomyReader, EfRoleTemplateTaxonomyReader>();
        services.AddScoped<IJobModerationReviewRepository, EfJobModerationReviewRepository>();
        services.AddScoped<ICandidateOrganisationBlockRepository, EfCandidateOrganisationBlockRepository>();
        services.AddScoped<IJobPublicationEventRepository, EfJobPublicationEventRepository>();
        services.AddScoped<EfJobLocationRepository>();
        services.AddScoped<IJobLocationRepository>(provider => provider.GetRequiredService<EfJobLocationRepository>());
        services.AddScoped<IJobDraftLocationStore>(provider => provider.GetRequiredService<EfJobLocationRepository>());
        services.AddScoped<IJobPublicationStore, EfJobPublicationStore>();
        services.AddScoped<IndiaWorks.Application.Features.E09.Implement.IEmployerApplicationNotificationQueue, IndiaWorks.Infrastructure.Persistence.Repositories.E09.EfEmployerApplicationNotificationQueue>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.ICandidateApplicationIdentityStore, IndiaWorks.Infrastructure.Persistence.Repositories.E08.EfCandidateApplicationIdentityStore>();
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
        services.AddScoped<IJobSearchRebuildStore, EfJobSearchRebuildStore>();
        services.AddScoped<IJobSearchReadStore, EfJobSearchReadStore>();
        services.AddScoped<IndiaWorks.Application.Features.E09.Implement.ISavedJobRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E09.EfSavedJobRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E09.Implement.IJobLinkRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E09.EfJobLinkRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E09.Implement.IJobAlertRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E09.EfJobAlertRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E09.Implement.INotificationDeliveryRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E09.EfNotificationDeliveryRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.IJobContactPolicyRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E08.EfJobContactPolicyRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E08.Implement.ICandidateApplicationRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E08.EfCandidateApplicationRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E07.Implement.ICandidateProfileRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E07.EfCandidateProfileRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E07.Implement.ICandidateCredentialRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E07.EfCandidateCredentialRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E07.Implement.ICandidateEducationRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E07.EfCandidateEducationRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E07.Implement.ICandidateSkillRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E07.EfCandidateSkillRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E07.Implement.ICandidateLanguageRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E07.EfCandidateLanguageRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E07.Implement.ICandidateLocationPreferenceRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E07.EfCandidateLocationPreferenceRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E07.Implement.ICandidateWorkPreferenceRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E07.EfCandidateWorkPreferenceRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.IJobApplicantsQueryRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E10.EfJobApplicantsQueryRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.IRecruitingRelationshipStageRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E10.EfRecruitingRelationshipStageRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.IRecruiterOwnerAssignmentRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E10.EfRecruiterOwnerAssignmentRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.IEmployerCandidateNotesRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E10.EfEmployerCandidateNotesRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.IEmployerCandidateTagsRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E10.EfEmployerCandidateTagsRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.IInterviewSchedulingRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E10.EfInterviewSchedulingRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Implement.IJobOfferLifecycleRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E10.EfJobOfferLifecycleRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E10.Synchronize.IApplicationCrmSynchronizationRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E10.EfApplicationCrmSynchronizationRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E07.Implement.ICandidateOccupationRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E07.EfCandidateOccupationRepository>();
        services.AddScoped<ICandidateSearchProjectionQueryRepository, EfCandidateSearchProjectionQueryRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E11.Implement.ICandidateSearchProjectionWriteRepository, EfCandidateSearchProjectionWriteRepository>();

        services.AddScoped<ICandidateContactRevealRepository, EfCandidateContactRevealRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E12.Implement.IPromotionProductRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E12.EfPromotionProductRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E12.Implement.IJobPromotionRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E12.EfJobPromotionRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E12.Implement.IPromotionAttributionEventRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E12.EfPromotionAttributionEventRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E14.Implement.IPaywallConversionAnalyticsRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E14.EfPaywallConversionAnalyticsRepository>();
        services.AddScoped<IndiaWorks.Application.Features.E14.Implement.IEmployerFunnelAggregateRepository, IndiaWorks.Infrastructure.Persistence.Repositories.E14.EfEmployerFunnelAggregateRepository>();
                services.Configure<AcquisitionMarketOptions>(options =>
                        {
                            var section = configuration.GetSection(AcquisitionMarketOptions.SectionName);
                            options.AllowedCountryCodes = section["AllowedCountryCodes"] ?? options.AllowedCountryCodes;
                            options.DefaultCountryCode = section["DefaultCountryCode"] ?? options.DefaultCountryCode;
                        });
                services.AddScoped<IAcquisitionLeadRepository, EfAcquisitionLeadRepository>();
                services.AddScoped<IMarketCatalog, EfMarketCatalog>();
                services.AddScoped<IMarketScopeResolver, MarketScopeResolver>();
                services.AddScoped<IMarketQuoteService, MarketQuoteService>();
                services.AddScoped<IJobMarketReader, EfAcquisitionDirectoryReaders>();
                services.AddScoped<ICandidateDirectory, EfAcquisitionDirectoryReaders>();
                services.AddScoped<IOrganisationDirectory, EfAcquisitionDirectoryReaders>();
                return services;
    }
}
