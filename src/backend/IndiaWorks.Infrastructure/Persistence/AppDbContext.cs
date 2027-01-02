using Microsoft.EntityFrameworkCore;
using IndiaWorks.Domain.E00;
using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E09;
using IndiaWorks.Domain.E10;
using IndiaWorks.Domain.E11;
using IndiaWorks.Domain.E12;
using IndiaWorks.Domain.E13;
using IndiaWorks.Domain.E14;
using IndiaWorks.Domain.E16;

namespace IndiaWorks.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<PaymentCheckout> PaymentCheckouts => Set<PaymentCheckout>();
    public DbSet<ExampleEntity> ExampleEntities => Set<ExampleEntity>();
    public DbSet<IndiaWorks.Domain.E09.EmployerApplicationNotification> EmployerApplicationNotifications => Set<IndiaWorks.Domain.E09.EmployerApplicationNotification>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<LoginIdentifier> LoginIdentifiers => Set<LoginIdentifier>();
    public DbSet<OtpChallenge> OtpChallenges => Set<OtpChallenge>();
    public DbSet<UserDevice> UserDevices => Set<UserDevice>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<Organisation> Organisations => Set<Organisation>();
    public DbSet<OrganisationIdentifier> OrganisationIdentifiers => Set<OrganisationIdentifier>();
    public DbSet<OrganisationMembership> OrganisationMemberships => Set<OrganisationMembership>();
    public DbSet<OrganisationInvitation> OrganisationInvitations => Set<OrganisationInvitation>();
    public DbSet<Geography> Geographies => Set<Geography>();
    public DbSet<TaxonomyVersion> TaxonomyVersions => Set<TaxonomyVersion>();
    public DbSet<JobFamily> JobFamilies => Set<JobFamily>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<RoleAlias> RoleAliases => Set<RoleAlias>();
    public DbSet<Specialisation> Specialisations => Set<Specialisation>();
    public DbSet<WorkContext> WorkContexts => Set<WorkContext>();
    public DbSet<Skill> Skills => Set<Skill>();
    public DbSet<CredentialType> CredentialTypes => Set<CredentialType>();
    public DbSet<AssetType> AssetTypes => Set<AssetType>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<SubscriptionPlanVersion> SubscriptionPlanVersions => Set<SubscriptionPlanVersion>();
    public DbSet<EntitlementDefinition> EntitlementDefinitions => Set<EntitlementDefinition>();
    public DbSet<PlanEntitlement> PlanEntitlements => Set<PlanEntitlement>();
    public DbSet<OrganisationSubscription> OrganisationSubscriptions => Set<OrganisationSubscription>();
    public DbSet<EntitlementUsageEvent> EntitlementUsageEvents => Set<EntitlementUsageEvent>();
    public DbSet<OrganisationCommercialAccessState> OrganisationCommercialAccessStates => Set<OrganisationCommercialAccessState>();
    public DbSet<OrganisationCandidateUnlock> OrganisationCandidateUnlocks => Set<OrganisationCandidateUnlock>();
    public DbSet<CandidatePaywallEvent> CandidatePaywallEvents => Set<CandidatePaywallEvent>();
    public DbSet<BillingWebhookInbox> BillingWebhookInbox => Set<BillingWebhookInbox>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<JobPosting> JobPostings => Set<JobPosting>();
    public DbSet<JobPostingRole> JobPostingRoles => Set<JobPostingRole>();
    public DbSet<JobLocation> JobLocations => Set<JobLocation>();
    public DbSet<JobExperienceRequirement> JobExperienceRequirements => Set<JobExperienceRequirement>();
        public DbSet<JobEducationRequirement> JobEducationRequirements => Set<JobEducationRequirement>();
        public DbSet<JobSkillRequirement> JobSkillRequirements => Set<JobSkillRequirement>();
        public DbSet<JobLanguageRequirement> JobLanguageRequirements => Set<JobLanguageRequirement>();
        public DbSet<JobCredentialRequirement> JobCredentialRequirements => Set<JobCredentialRequirement>();
        public DbSet<JobAssetRequirement> JobAssetRequirements => Set<JobAssetRequirement>();
    public DbSet<JobSchedule> JobSchedules => Set<JobSchedule>();
    public DbSet<JobContactWindow> JobContactWindows => Set<JobContactWindow>();
    public DbSet<CompensationPackage> CompensationPackages => Set<CompensationPackage>();
    public DbSet<BonusComponent> BonusComponents => Set<BonusComponent>();
    public DbSet<BenefitType> BenefitTypes => Set<BenefitType>();
    public DbSet<JobBenefit> JobBenefits => Set<JobBenefit>();
    public DbSet<JobInterviewWindow> JobInterviewWindows => Set<JobInterviewWindow>();
    public DbSet<JobScreeningQuestion> JobScreeningQuestions => Set<JobScreeningQuestion>();
    public DbSet<JobModerationReview> JobModerationReviews => Set<JobModerationReview>();
    public DbSet<MarketplaceReport> MarketplaceReports => Set<MarketplaceReport>();
    public DbSet<JobPublicationEvent> JobPublicationEvents => Set<JobPublicationEvent>();
    public DbSet<CandidateProfile> CandidateProfiles => Set<CandidateProfile>();
    public DbSet<CandidateOccupation> CandidateOccupations => Set<CandidateOccupation>();
    public DbSet<CandidateEducation> CandidateEducations => Set<CandidateEducation>();
    public DbSet<CandidateSkill> CandidateSkills => Set<CandidateSkill>();
    public DbSet<CandidateLanguage> CandidateLanguages => Set<CandidateLanguage>();
    public DbSet<CandidateCredential> CandidateCredentials => Set<CandidateCredential>();
    public DbSet<CandidateAsset> CandidateAssets => Set<CandidateAsset>();
    public DbSet<CandidateWorkPreference> CandidateWorkPreferences => Set<CandidateWorkPreference>();
    public DbSet<CandidateLocationPreference> CandidateLocationPreferences => Set<CandidateLocationPreference>();
    public DbSet<CandidateConsent> CandidateConsents => Set<CandidateConsent>();
    public DbSet<JobSearchProjection> JobSearchProjections => Set<JobSearchProjection>();
    public DbSet<JobSearchSkillBridge> JobSearchSkillBridges => Set<JobSearchSkillBridge>();
    public DbSet<JobSearchLanguageBridge> JobSearchLanguageBridges => Set<JobSearchLanguageBridge>();
    public DbSet<JobSearchCredentialBridge> JobSearchCredentialBridges => Set<JobSearchCredentialBridge>();
    public DbSet<JobSearchAssetBridge> JobSearchAssetBridges => Set<JobSearchAssetBridge>();
    public DbSet<JobSearchBenefitBridge> JobSearchBenefitBridges => Set<JobSearchBenefitBridge>();
    public DbSet<JobSearchGeographyBridge> JobSearchGeographyBridges => Set<JobSearchGeographyBridge>();
    public DbSet<JobImpression> JobImpressions => Set<JobImpression>();
    public DbSet<JobSearchEvent> JobSearchEvents => Set<JobSearchEvent>();
    public DbSet<CandidateAccessEvent> CandidateAccessEvents => Set<CandidateAccessEvent>();
    public DbSet<ApplicationFunnelEvent> ApplicationFunnelEvents => Set<ApplicationFunnelEvent>();
    public DbSet<SavedJob> SavedJobs => Set<SavedJob>();
    public DbSet<JobPublicLink> JobPublicLinks => Set<JobPublicLink>();
    public DbSet<JobShareLink> JobShareLinks => Set<JobShareLink>();
    public DbSet<CandidateApplication> CandidateApplications => Set<CandidateApplication>();
    public DbSet<ApplicationSnapshot> ApplicationSnapshots => Set<ApplicationSnapshot>();
    public DbSet<ApplicationRequirementAnswer> ApplicationRequirementAnswers => Set<ApplicationRequirementAnswer>();
    public DbSet<ApplicationEvent> ApplicationEvents => Set<ApplicationEvent>();
    public DbSet<CandidateContactEvent> CandidateContactEvents => Set<CandidateContactEvent>();
    public DbSet<SavedJobSearch> SavedJobSearches => Set<SavedJobSearch>();
    public DbSet<JobAlertSubscription> JobAlertSubscriptions => Set<JobAlertSubscription>();
    public DbSet<JobAlertRun> JobAlertRuns => Set<JobAlertRun>();
    public DbSet<JobAlertDelivery> JobAlertDeliveries => Set<JobAlertDelivery>();
    public DbSet<EmployerCandidateRelationship> EmployerCandidateRelationships => Set<EmployerCandidateRelationship>();
    public DbSet<EmployerCandidateRelationshipJob> EmployerCandidateRelationshipJobs => Set<EmployerCandidateRelationshipJob>();
    public DbSet<EmployerCandidateNote> EmployerCandidateNotes => Set<EmployerCandidateNote>();
    public DbSet<EmployerCandidateTag> EmployerCandidateTags => Set<EmployerCandidateTag>();
    public DbSet<EmployerCandidateTagAssignment> EmployerCandidateTagAssignments => Set<EmployerCandidateTagAssignment>();
    public DbSet<Interview> Interviews => Set<Interview>();
    public DbSet<JobOffer> JobOffers => Set<JobOffer>();
    public DbSet<CandidateSearchProjection> CandidateSearchProjections => Set<CandidateSearchProjection>();
    public DbSet<CandidateSearchSkillBridge> CandidateSearchSkillBridges => Set<CandidateSearchSkillBridge>();
    public DbSet<CandidateSearchLanguageBridge> CandidateSearchLanguageBridges => Set<CandidateSearchLanguageBridge>();
    public DbSet<CandidateSearchCredentialBridge> CandidateSearchCredentialBridges => Set<CandidateSearchCredentialBridge>();
    public DbSet<CandidateSearchGeographyBridge> CandidateSearchGeographyBridges => Set<CandidateSearchGeographyBridge>();
    public DbSet<CandidateSearchRoleBridge> CandidateSearchRoleBridges => Set<CandidateSearchRoleBridge>();
    public DbSet<CandidateSearchWorkPreferenceBridge> CandidateSearchWorkPreferenceBridges => Set<CandidateSearchWorkPreferenceBridge>();
    public DbSet<CandidateContactReveal> CandidateContactReveals => Set<CandidateContactReveal>();
    public DbSet<CandidateOrganisationBlock> CandidateOrganisationBlocks => Set<CandidateOrganisationBlock>();
    public DbSet<PromotionProduct> PromotionProducts => Set<PromotionProduct>();
    public DbSet<JobPromotion> JobPromotions => Set<JobPromotion>();
    public DbSet<PromotionAttributionEvent> PromotionAttributionEvents => Set<PromotionAttributionEvent>();
        public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();
        public DbSet<NotificationDelivery> NotificationDeliveries => Set<NotificationDelivery>();
    public DbSet<IndiaWorks.Domain.E15.QueryPlanReviewLog> QueryPlanReviewLogs => Set<IndiaWorks.Domain.E15.QueryPlanReviewLog>();
    public DbSet<AcquisitionLead> AcquisitionLeads => Set<AcquisitionLead>();
    public DbSet<AcquisitionLeadConsent> AcquisitionLeadConsents => Set<AcquisitionLeadConsent>();
    public DbSet<AcquisitionReceipt> AcquisitionReceipts => Set<AcquisitionReceipt>();
    public DbSet<AcquisitionAuditEntry> AcquisitionAuditEntries => Set<AcquisitionAuditEntry>();
    public DbSet<Market> Markets => Set<Market>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}