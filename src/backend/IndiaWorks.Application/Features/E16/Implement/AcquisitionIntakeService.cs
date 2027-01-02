using Microsoft.Extensions.Options;
using IndiaWorks.Application.Features.E15.Implement;
using IndiaWorks.Application.Features.E16.Ports;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E16;

namespace IndiaWorks.Application.Features.E16.Implement;

public sealed class AcquisitionIntakeService : IAcquisitionIntakeService
{
    private const string MissingConsentVersion = "MissingConsentVersion";
    private const string MissingContact = "MissingContact";
    private const string InvalidContact = "InvalidContact";

    private readonly IAcquisitionLeadRepository _repository;
    private readonly IJobMarketReader _jobMarket;
    private readonly ICandidateDirectory _candidates;
    private readonly IOrganisationDirectory _organisations;
    private readonly IPiiProtector _pii;
    private readonly TimeProvider _clock;
    private readonly AcquisitionMarketOptions _options;

    public AcquisitionIntakeService(
        IAcquisitionLeadRepository repository,
        IJobMarketReader jobMarket,
        ICandidateDirectory candidates,
        IOrganisationDirectory organisations,
        IPiiProtector pii,
        TimeProvider clock,
        IOptions<AcquisitionMarketOptions> options)
    {
        _repository = repository;
        _jobMarket = jobMarket;
        _candidates = candidates;
        _organisations = organisations;
        _pii = pii;
        _clock = clock;
        _options = options.Value;
    }

    public async Task<AcquisitionLeadResult> RecordLeadAsync(AcquisitionLeadInput input, CancellationToken ct = default)
    {
        ValidateInput(input);

        var now = _clock.GetUtcNow().UtcDateTime;
        var country = NormalizeCountry(input.CountryCode);
        if (!_options.AllowedCountries.Contains(country))
            throw new AcquisitionMarketNotEnabledException(country);

        var reviewReasons = new List<string>();
        AcquisitionMatchStatus matchStatus = AcquisitionMatchStatus.Unmatched;
        Guid? geographyId = null;

        if (input.JobPostingId is { } jobPostingId)
        {
            var job = await _jobMarket.GetJobMarketAsync(jobPostingId, ct);
            if (job is null)
            {
                reviewReasons.Add("MissingJob");
            }
            else
            {
                if (string.IsNullOrWhiteSpace(job.CountryCode))
                {
                    reviewReasons.Add("MissingJobLocation");
                }
                else if (!string.Equals(job.CountryCode, country, StringComparison.OrdinalIgnoreCase))
                {
                    throw new AcquisitionMarketMismatchException(country, job.CountryCode);
                }
                else
                {
                    geographyId = job.GeographyId;
                }

                if (job.Status is DraftStatus.Closed or DraftStatus.Cancelled or DraftStatus.Expired)
                {
                    reviewReasons.Add("ClosedJob");
                    matchStatus = AcquisitionMatchStatus.ClosedJob;
                }
                else if (job.Status != DraftStatus.Published)
                {
                    reviewReasons.Add("JobNotOpen");
                }
            }
        }

        var candidateVerified = input.CandidateProfileId is not null;
        var organisationVerified = input.OrganisationId is not null;

        if (candidateVerified && !await _candidates.ExistsActiveAsync(input.CandidateProfileId!.Value, ct))
        {
            reviewReasons.Add("MissingCandidate");
            candidateVerified = false;
        }

        if (organisationVerified && !await _organisations.ExistsAsync(input.OrganisationId!.Value, ct))
        {
            reviewReasons.Add("MissingOrganisation");
            organisationVerified = false;
        }

        if (candidateVerified && organisationVerified)
        {
            reviewReasons.Add("MultipleMatches");
            candidateVerified = false;
            organisationVerified = false;
            matchStatus = AcquisitionMatchStatus.Ambiguous;
        }

        if (candidateVerified)
        {
            matchStatus = AcquisitionMatchStatus.VerifiedCandidate;
        }
        else if (organisationVerified)
        {
            matchStatus = AcquisitionMatchStatus.VerifiedOrganisation;
        }

        var email = NormalizeEmail(input.ContactEmail);
        var phone = NormalizePhone(input.ContactPhone);
        if (input.ContactEmail is not null && email is null)
            reviewReasons.Add(InvalidContact);
        if (input.ContactPhone is not null && phone is null)
            reviewReasons.Add(InvalidContact);
        if (string.IsNullOrWhiteSpace(input.ContactName)
            && string.IsNullOrWhiteSpace(input.ContactEmail)
            && string.IsNullOrWhiteSpace(input.ContactPhone))
            reviewReasons.Add(MissingContact);

        var emailHash = email is null ? null : Sha256Hex(email);
        var phoneHash = phone is null ? null : Sha256Hex(phone);

        if (candidateVerified || organisationVerified || emailHash is not null || phoneHash is not null)
        {
            if (await _repository.FindIdentityConflictAsync(
                    input.CandidateProfileId,
                    input.OrganisationId,
                    emailHash,
                    phoneHash,
                    ct))
            {
                reviewReasons.Add("IdentityConflict");
                candidateVerified = false;
                organisationVerified = false;
            }
        }

        var marketing = ResolveConsent(
            input.MarketingNoticeVersion,
            input.MarketingGranted,
            input.MarketingGrantedAt,
            now,
            reviewReasons);
        var followUp = ResolveConsent(
            input.FollowUpNoticeVersion,
            input.FollowUpGranted,
            input.FollowUpGrantedAt,
            now,
            reviewReasons);

        var lead = AcquisitionLead.Create(
            input.LeadType,
            input.Source,
            input.SourceAccountId,
            input.CampaignId,
            input.JobPostingId,
            input.OrganisationId,
            input.CandidateProfileId,
            matchStatus,
            reviewReasons.Count == 0 ? null : string.Join(";", reviewReasons),
            input.ContactName,
            input.ContactEmail is null ? null : _pii.Encrypt(input.ContactEmail.Trim()),
            input.ContactPhone is null ? null : _pii.Encrypt(input.ContactPhone.Trim()),
            emailHash,
            phoneHash,
            country,
            geographyId,
            now);

        lead.AddConsent(CreateConsent(lead.Id, AcquisitionConsentPurpose.Marketing, marketing, now));
        lead.AddConsent(CreateConsent(lead.Id, AcquisitionConsentPurpose.FollowUp, followUp, now));

        var payloadHash = Sha256Hex(string.Join('\n',
            input.LeadType.ToString(),
            input.Source.ToString(),
            input.SourceAccountId,
            input.SourceEventId,
            input.JobPostingId?.ToString() ?? string.Empty,
            input.OrganisationId?.ToString() ?? string.Empty,
            input.CandidateProfileId?.ToString() ?? string.Empty,
            emailHash ?? string.Empty,
            phoneHash ?? string.Empty,
            country));

        var receipt = AcquisitionReceipt.Create(
            input.SourceAccountId,
            input.SourceEventId,
            lead.Id,
            lead.State == AcquisitionLeadState.NeedsReview
                ? AcquisitionReceiptOutcome.NeedsReview
                : AcquisitionReceiptOutcome.Processed,
            payloadHash,
            input.CorrelationId,
            now);

        var audit = AcquisitionAuditEntry.Create(
            lead.Id,
            "Intake",
            "System",
            null,
            reviewReasons.Count == 0 ? "IntakeProcessed" : string.Join(";", reviewReasons),
            input.CorrelationId,
            lead.State == AcquisitionLeadState.NeedsReview ? "NeedsReview" : "Processed",
            null,
            now);

        var persisted = await _repository.RecordLeadWithReceiptAsync(lead, receipt, audit, ct);
        var resultLead = persisted.IsNew ? lead : persisted.Lead ?? lead;
        return ToResult(resultLead, persisted.Receipt, persisted.IsNew);
    }

    private static void ValidateInput(AcquisitionLeadInput input)
    {
        if (!Enum.IsDefined(input.LeadType))
            throw new ArgumentException($"'{input.LeadType}' is not a supported lead type.", nameof(input));
        if (!Enum.IsDefined(input.Source))
            throw new ArgumentException($"'{input.Source}' is not a supported source.", nameof(input));
        ArgumentException.ThrowIfNullOrWhiteSpace(input.SourceAccountId, nameof(input));
        ArgumentException.ThrowIfNullOrWhiteSpace(input.SourceEventId, nameof(input));
        ArgumentException.ThrowIfNullOrWhiteSpace(input.CountryCode, nameof(input));
        ArgumentException.ThrowIfNullOrWhiteSpace(input.CorrelationId, nameof(input));
    }

    private static (AcquisitionConsentStatus Status, string NoticeVersion, DateTime? At) ResolveConsent(
        string? noticeVersion,
        bool? granted,
        DateTime? grantedAt,
        DateTime now,
        List<string> reviewReasons)
    {
        if (granted == true)
        {
            if (string.IsNullOrWhiteSpace(noticeVersion))
            {
                reviewReasons.Add(MissingConsentVersion);
                return (AcquisitionConsentStatus.Pending, "missing", null);
            }

            return (AcquisitionConsentStatus.Granted, noticeVersion.Trim(), grantedAt ?? now);
        }

        if (granted == false)
            return (AcquisitionConsentStatus.Withdrawn, string.IsNullOrWhiteSpace(noticeVersion) ? "missing" : noticeVersion.Trim(), grantedAt ?? now);

        return (AcquisitionConsentStatus.Pending, string.IsNullOrWhiteSpace(noticeVersion) ? "missing" : noticeVersion.Trim(), null);
    }

    private static AcquisitionLeadConsent CreateConsent(
        Guid leadId,
        AcquisitionConsentPurpose purpose,
        (AcquisitionConsentStatus Status, string NoticeVersion, DateTime? At) consent,
        DateTime now)
    {
        var entity = AcquisitionLeadConsent.Create(leadId, purpose, consent.NoticeVersion, source: null, now);
        switch (consent.Status)
        {
            case AcquisitionConsentStatus.Granted:
                entity.Grant(consent.At ?? now);
                break;
            case AcquisitionConsentStatus.Withdrawn:
                entity.Withdraw(consent.At ?? now);
                break;
            case AcquisitionConsentStatus.Expired:
                entity.Expire(consent.At ?? now);
                break;
        }

        return entity;
    }

    private AcquisitionLeadResult ToResult(AcquisitionLead lead, AcquisitionReceipt receipt, bool isNew)
    {
        return new AcquisitionLeadResult(
            lead.Id,
            receipt.Id,
            lead.State,
            lead.MatchStatus,
            lead.ReviewReason,
            isNew,
            lead.ContactEmailEncrypted is null ? null : _pii.MaskEmail(_pii.Decrypt(lead.ContactEmailEncrypted)),
            lead.ContactPhoneEncrypted is null ? null : _pii.MaskPhone(_pii.Decrypt(lead.ContactPhoneEncrypted)),
            lead.CreatedAt);
    }

    private static string NormalizeCountry(string countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode) || countryCode.Trim().Length != 2 || !countryCode.Trim().All(char.IsAsciiLetter))
            throw new ArgumentException("CountryCode must be a two-letter ISO 3166-1 alpha-2 code.", nameof(countryCode));
        return countryCode.Trim().ToUpperInvariant();
    }

    private static string? NormalizeEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return null;
        var trimmed = email.Trim().ToLowerInvariant();
        var at = trimmed.IndexOf('@');
        if (at <= 0 || at == trimmed.Length - 1)
            return null;
        var dot = trimmed.IndexOf('.', at + 1);
        if (dot <= at + 1 || dot == trimmed.Length - 1)
            return null;
        return trimmed;
    }

    private static string? NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return null;
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        return digits.Length >= 7 ? digits : null;
    }

    private static string Sha256Hex(string value)
    {
        var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}

public interface IAcquisitionIntakeService
{
    Task<AcquisitionLeadResult> RecordLeadAsync(AcquisitionLeadInput input, CancellationToken ct = default);
}
