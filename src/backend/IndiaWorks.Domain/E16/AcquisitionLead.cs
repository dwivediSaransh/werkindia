namespace IndiaWorks.Domain.E16;

/// <summary>
/// Durable inbound candidate interest or employer enquiry.
///
/// The lead is intentionally separate from a CandidateProfile, Organisation, JobPosting and
/// CandidateApplication. It may reference those canonical records only when the approved intake
/// flow has an explicit verified match; otherwise it stays unmatched and available for review.
/// Contact values are stored encrypted by the application boundary, with salted-free SHA-256
/// hashes used only for duplicate/ambiguous matching. Ordinary projections never contain either.
/// </summary>
public sealed class AcquisitionLead
{
    private readonly List<AcquisitionLeadConsent> _consents = new();
    private readonly List<AcquisitionAuditEntry> _auditEntries = new();

    public Guid Id { get; private set; }
    public AcquisitionLeadType LeadType { get; private set; }
    public AcquisitionLeadState State { get; private set; }
    public AcquisitionSource Source { get; private set; }
    public string SourceAccountId { get; private set; } = default!;
    public string? CampaignId { get; private set; }
    public Guid? JobPostingId { get; private set; }
    public Guid? OrganisationId { get; private set; }
    public Guid? CandidateProfileId { get; private set; }
    public AcquisitionMatchStatus MatchStatus { get; private set; }
    public string? ReviewReason { get; private set; }

    public string? ContactName { get; private set; }
    public string? ContactEmailEncrypted { get; private set; }
    public string? ContactPhoneEncrypted { get; private set; }
    public string? ContactEmailHash { get; private set; }
    public string? ContactPhoneHash { get; private set; }

    public string CountryCode { get; private set; } = default!;
    public Guid? GeographyId { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? AnonymizedAt { get; private set; }
    public string? AnonymizationReason { get; private set; }

    public IReadOnlyCollection<AcquisitionLeadConsent> Consents => _consents.AsReadOnly();
    public IReadOnlyCollection<AcquisitionAuditEntry> AuditEntries => _auditEntries.AsReadOnly();

    private AcquisitionLead()
    {
    }

    public static AcquisitionLead Create(
        AcquisitionLeadType leadType,
        AcquisitionSource source,
        string sourceAccountId,
        string? campaignId,
        Guid? jobPostingId,
        Guid? organisationId,
        Guid? candidateProfileId,
        AcquisitionMatchStatus matchStatus,
        string? reviewReason,
        string? contactName,
        string? contactEmailEncrypted,
        string? contactPhoneEncrypted,
        string? contactEmailHash,
        string? contactPhoneHash,
        string countryCode,
        Guid? geographyId,
        DateTime now)
    {
        if (!Enum.IsDefined(leadType))
            throw new ArgumentOutOfRangeException(nameof(leadType), $"'{leadType}' is not a supported lead type.");
        if (!Enum.IsDefined(source))
            throw new ArgumentOutOfRangeException(nameof(source), $"'{source}' is not a supported source.");
        if (!Enum.IsDefined(matchStatus))
            throw new ArgumentOutOfRangeException(nameof(matchStatus), $"'{matchStatus}' is not a supported match status.");

        ArgumentException.ThrowIfNullOrWhiteSpace(sourceAccountId, nameof(sourceAccountId));
        var normalisedCountry = NormaliseCountry(countryCode, nameof(countryCode));

        if (matchStatus == AcquisitionMatchStatus.VerifiedCandidate && candidateProfileId is null)
            throw new ArgumentException("A verified candidate match requires CandidateProfileId.", nameof(candidateProfileId));
        if (matchStatus == AcquisitionMatchStatus.VerifiedOrganisation && organisationId is null)
            throw new ArgumentException("A verified organisation match requires OrganisationId.", nameof(organisationId));

        if (contactEmailHash is not null && string.IsNullOrWhiteSpace(contactEmailEncrypted))
            throw new ArgumentException("An email hash requires encrypted contact email.", nameof(contactEmailEncrypted));
        if (contactPhoneHash is not null && string.IsNullOrWhiteSpace(contactPhoneEncrypted))
            throw new ArgumentException("A phone hash requires encrypted contact phone.", nameof(contactPhoneEncrypted));

        var state = string.IsNullOrWhiteSpace(reviewReason)
            ? AcquisitionLeadState.New
            : AcquisitionLeadState.NeedsReview;

        return new AcquisitionLead
        {
            Id = Guid.NewGuid(),
            LeadType = leadType,
            State = state,
            Source = source,
            SourceAccountId = sourceAccountId.Trim(),
            CampaignId = string.IsNullOrWhiteSpace(campaignId) ? null : campaignId.Trim(),
            JobPostingId = jobPostingId,
            OrganisationId = organisationId,
            CandidateProfileId = candidateProfileId,
            MatchStatus = matchStatus,
            ReviewReason = string.IsNullOrWhiteSpace(reviewReason) ? null : reviewReason.Trim(),
            ContactName = string.IsNullOrWhiteSpace(contactName) ? null : contactName.Trim(),
            ContactEmailEncrypted = contactEmailEncrypted,
            ContactPhoneEncrypted = contactPhoneEncrypted,
            ContactEmailHash = contactEmailHash,
            ContactPhoneHash = contactPhoneHash,
            CountryCode = normalisedCountry,
            GeographyId = geographyId,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void MarkNeedsReview(string reason, AcquisitionMatchStatus matchStatus, DateTime at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason, nameof(reason));
        if (!Enum.IsDefined(matchStatus))
            throw new ArgumentOutOfRangeException(nameof(matchStatus), $"'{matchStatus}' is not a supported match status.");
        if (State == AcquisitionLeadState.Anonymized)
            throw new InvalidOperationException("An anonymised lead cannot be routed to review.");

        State = AcquisitionLeadState.NeedsReview;
        ReviewReason = reason.Trim();
        MatchStatus = matchStatus;
        UpdatedAt = at;
    }

    public void MarkNeedsReview(string reason, DateTime at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason, nameof(reason));
        if (State == AcquisitionLeadState.Anonymized)
            throw new InvalidOperationException("An anonymised lead cannot be routed to review.");

        State = AcquisitionLeadState.NeedsReview;
        ReviewReason = reason.Trim();
        UpdatedAt = at;
    }

    public bool WithdrawConsent(AcquisitionConsentPurpose purpose, DateTime at)
    {
        var consent = _consents.FirstOrDefault(c => c.Purpose == purpose);
        if (consent is null || consent.Status != AcquisitionConsentStatus.Granted)
            return false;

        consent.Withdraw(at);
        UpdatedAt = at;
        return true;
    }

    public bool IsMarketingEligible(DateTime at) => HasActiveConsent(AcquisitionConsentPurpose.Marketing, at);

    public bool IsFollowUpEligible(DateTime at) => HasActiveConsent(AcquisitionConsentPurpose.FollowUp, at);

    public bool HasActiveConsent(AcquisitionConsentPurpose purpose, DateTime at) =>
        _consents.Any(c => c.Purpose == purpose && c.IsGrantedFor(at));

    public void Anonymize(DateTime at, string reason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason, nameof(reason));
        if (State == AcquisitionLeadState.Anonymized)
            throw new InvalidOperationException("Lead is already anonymised.");

        ContactName = null;
        ContactEmailEncrypted = null;
        ContactPhoneEncrypted = null;
        ContactEmailHash = null;
        ContactPhoneHash = null;
        State = AcquisitionLeadState.Anonymized;
        AnonymizedAt = at;
        AnonymizationReason = reason.Trim();
        UpdatedAt = at;
    }

    public void AddConsent(AcquisitionLeadConsent consent)
    {
        if (consent is null)
            throw new ArgumentNullException(nameof(consent));
        if (consent.LeadId != Id)
            throw new ArgumentException("Consent lead id does not match the acquisition lead.", nameof(consent));
        if (_consents.Any(c => c.Purpose == consent.Purpose && c.NoticeVersion == consent.NoticeVersion))
            throw new InvalidOperationException("Duplicate consent purpose/notice version.");

        _consents.Add(consent);
        UpdatedAt = consent.CreatedAt;
    }

    public void AddAuditEntry(AcquisitionAuditEntry entry)
    {
        if (entry is null)
            throw new ArgumentNullException(nameof(entry));
        if (entry.LeadId is not null && entry.LeadId != Id)
            throw new ArgumentException("Audit entry lead id does not match the acquisition lead.", nameof(entry));

        _auditEntries.Add(entry);
        UpdatedAt = DateTime.UtcNow;
    }

    private static string NormaliseCountry(string countryCode, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(countryCode))
            throw new ArgumentException("CountryCode must be supplied.", parameterName);
        if (countryCode.Length != 2 || !countryCode.All(char.IsAsciiLetter))
            throw new ArgumentException("CountryCode must be a two-letter ISO 3166-1 alpha-2 code.", parameterName);

        return countryCode.ToUpperInvariant();
    }
}
