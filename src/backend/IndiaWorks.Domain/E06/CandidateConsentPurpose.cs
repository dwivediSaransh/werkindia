namespace IndiaWorks.Domain.E06;

/// <summary>
/// Purpose-scoped consent purposes from the approved candidate privacy model. Consent is
/// always recorded per purpose so that withdrawing one purpose (for example talent-pool
/// discovery) never disables application processing or job alerts.
/// </summary>
public enum CandidateConsentPurpose
{
    JobApplicationProcessing = 1,
    EmployerContact = 2,
    TalentPoolDiscovery = 3,
    WhatsAppJobAlerts = 4,
    IdentityVerification = 5
}
