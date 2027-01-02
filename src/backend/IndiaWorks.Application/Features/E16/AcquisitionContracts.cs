namespace IndiaWorks.Application.Features.E16;

using IndiaWorks.Domain.E16;

/// <summary>
/// Market configuration for acquisition intake. The default launch market is India only.
/// A synthetic second-country fixture can enable additional country codes through protected
/// configuration without changing the canonical Geography model.
/// </summary>
public sealed class AcquisitionMarketOptions
{
    public const string SectionName = "IndiaWorks:Acquisition:Markets";

    public string AllowedCountryCodes { get; set; } = "IN";
    public string DefaultCountryCode { get; set; } = "IN";

    public IReadOnlySet<string> AllowedCountries =>
        new HashSet<string>(
            AllowedCountryCodes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(code => code.ToUpperInvariant()),
            StringComparer.Ordinal);
}

public enum AcquisitionLeadAccessScope
{
    None = 0,
    Support = 1,
    Operator = 2
}

public sealed record AcquisitionLeadInput(
    AcquisitionLeadType LeadType,
    AcquisitionSource Source,
    string SourceAccountId,
    string SourceEventId,
    string? CampaignId,
    Guid? JobPostingId,
    Guid? OrganisationId,
    Guid? CandidateProfileId,
    string? ContactName,
    string? ContactEmail,
    string? ContactPhone,
    string CountryCode,
    string? MarketingNoticeVersion,
    bool? MarketingGranted,
    DateTime? MarketingGrantedAt,
    string? FollowUpNoticeVersion,
    bool? FollowUpGranted,
    DateTime? FollowUpGrantedAt,
    string CorrelationId);

public sealed record AcquisitionLeadResult(
    Guid? LeadId,
    Guid ReceiptId,
    AcquisitionLeadState? State,
    AcquisitionMatchStatus? MatchStatus,
    string? ReviewReason,
    bool IsNew,
    string? MaskedEmail,
    string? MaskedPhone,
    DateTime CreatedAt);

public sealed record AcquisitionLeadSummary(
    Guid LeadId,
    AcquisitionLeadType LeadType,
    AcquisitionLeadState State,
    AcquisitionSource Source,
    string CountryCode,
    Guid? JobPostingId,
    Guid? OrganisationId,
    Guid? CandidateProfileId,
    AcquisitionMatchStatus MatchStatus,
    string? ReviewReason,
    DateTime CreatedAt,
    DateTime? AnonymizedAt);

public sealed record AcquisitionLeadConsentView(
    AcquisitionConsentPurpose Purpose,
    string NoticeVersion,
    AcquisitionConsentStatus Status,
    DateTime? GrantedAt,
    DateTime? WithdrawnAt,
    DateTime? ExpiresAt);

public sealed record AcquisitionLeadView(
    AcquisitionLeadSummary Summary,
    bool ContactAccessAllowed,
    string? ContactName,
    string? ContactEmail,
    string? ContactPhone,
    bool IsMarketingEligible,
    bool IsFollowUpEligible,
    IReadOnlyList<AcquisitionLeadConsentView> Consents);

public sealed record AcquisitionPersistenceResult(
    AcquisitionReceipt Receipt,
    AcquisitionLead? Lead,
    bool IsNew);

public sealed record MarketLeadCount(string CountryCode, string? Currency, bool MarketEnabled, int LeadCount);
