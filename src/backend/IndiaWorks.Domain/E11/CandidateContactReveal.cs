using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E04;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Domain.E11;

/// <summary>
/// Supported contact disclosure scopes for <see cref="CandidateContactReveal"/>.
/// </summary>
public static class CandidateContactRevealScope
{
    public const string PhoneEmail = "PHONE_EMAIL";
    public const string PhoneOnly = "PHONE_ONLY";
    public const string EmailOnly = "EMAIL_ONLY";

    private static readonly HashSet<string> Supported = new(StringComparer.OrdinalIgnoreCase)
    {
        PhoneEmail,
        PhoneOnly,
        EmailOnly
    };

    public static bool IsValid(string? scope) =>
        !string.IsNullOrWhiteSpace(scope) && Supported.Contains(scope.Trim());
}

/// <summary>
/// Standard audit reasons for candidate contact disclosure.
/// </summary>
public static class CandidateContactRevealReason
{
    public const string RecruitmentOutreach = "RECRUITMENT_OUTREACH";
    public const string ShortlistFollowUp = "SHORTLIST_FOLLOW_UP";
    public const string InterviewCoordination = "INTERVIEW_COORDINATION";
    public const string OfferDiscussion = "OFFER_DISCUSSION";
    public const string ApplicationFollowUp = "APPLICATION_FOLLOW_UP";
}

/// <summary>
/// Stable machine-readable error codes for candidate contact reveal operations.
/// </summary>
public static class CandidateContactRevealErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string Forbidden = "FORBIDDEN";
    public const string ContactNotAvailable = "CONTACT_NOT_AVAILABLE";
    public const string ContactRevealNotAllowed = "CONTACT_REVEAL_NOT_ALLOWED";
    public const string OutsideContactWindow = "OUTSIDE_CONTACT_WINDOW";
}

/// <summary>
/// Immutable audit record for an employer disclosing a candidate's contact details.
/// Separate from <see cref="OrganisationCandidateUnlock"/> (which grants full professional profile access).
/// Audits who (<see cref="EmployerUserAccountId"/>), when (<see cref="RevealedAt"/>),
/// job (<see cref="JobPostingId"/>), and reason (<see cref="Reason"/>), without storing raw contact PII.
/// </summary>
public sealed class CandidateContactReveal
{
    public const int MaxRevealScopeLength = 30;
    public const int MaxReasonLength = 200;
    public const int MaxIdempotencyKeyLength = 120;

    public Guid Id { get; private set; }
    public Guid OrganisationId { get; private set; }
    public Guid EmployerUserAccountId { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public Guid? JobPostingId { get; private set; }
    public Guid? EntitlementUsageEventId { get; private set; }
    public string RevealScope { get; private set; } = CandidateContactRevealScope.PhoneEmail;
    public string Reason { get; private set; } = CandidateContactRevealReason.RecruitmentOutreach;
    public string IdempotencyKey { get; private set; } = string.Empty;
    public DateTime RevealedAt { get; private set; }

    // Navigation properties
    public Organisation? Organisation { get; private set; }
    public UserAccount? EmployerUserAccount { get; private set; }
    public CandidateProfile? CandidateProfile { get; private set; }
    public JobPosting? JobPosting { get; private set; }
    public EntitlementUsageEvent? EntitlementUsageEvent { get; private set; }

    private CandidateContactReveal() { }

    public static CandidateContactReveal Create(
        Guid organisationId,
        Guid employerUserAccountId,
        Guid candidateProfileId,
        string idempotencyKey,
        Guid? jobPostingId = null,
        Guid? entitlementUsageEventId = null,
        string? revealScope = CandidateContactRevealScope.PhoneEmail,
        string? reason = CandidateContactRevealReason.RecruitmentOutreach,
        DateTime? revealedAt = null)
    {
        if (organisationId == Guid.Empty)
            throw new ArgumentException("OrganisationId must not be empty.", nameof(organisationId));

        if (employerUserAccountId == Guid.Empty)
            throw new ArgumentException("EmployerUserAccountId must not be empty.", nameof(employerUserAccountId));

        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId must not be empty.", nameof(candidateProfileId));

        if (jobPostingId.HasValue && jobPostingId.Value == Guid.Empty)
            throw new ArgumentException("JobPostingId must not be empty when supplied.", nameof(jobPostingId));

        if (entitlementUsageEventId.HasValue && entitlementUsageEventId.Value == Guid.Empty)
            throw new ArgumentException("EntitlementUsageEventId must not be empty when supplied.", nameof(entitlementUsageEventId));

        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey, nameof(idempotencyKey));
        var normalizedKey = idempotencyKey.Trim();
        if (normalizedKey.Length > MaxIdempotencyKeyLength)
            throw new ArgumentOutOfRangeException(nameof(idempotencyKey), $"IdempotencyKey cannot exceed {MaxIdempotencyKeyLength} characters.");

        var normalizedScope = string.IsNullOrWhiteSpace(revealScope)
            ? CandidateContactRevealScope.PhoneEmail
            : revealScope.Trim().ToUpperInvariant();

        if (normalizedScope.Length > MaxRevealScopeLength || !CandidateContactRevealScope.IsValid(normalizedScope))
            throw new ArgumentException($"Unsupported reveal scope '{revealScope}'.", nameof(revealScope));

        var normalizedReason = string.IsNullOrWhiteSpace(reason)
            ? CandidateContactRevealReason.RecruitmentOutreach
            : reason.Trim();

        if (normalizedReason.Length > MaxReasonLength)
            throw new ArgumentOutOfRangeException(nameof(reason), $"Reason cannot exceed {MaxReasonLength} characters.");

        var timestamp = NormalizeUtcTimestamp(revealedAt ?? DateTime.UtcNow, nameof(revealedAt));

        return new CandidateContactReveal
        {
            Id = Guid.NewGuid(),
            OrganisationId = organisationId,
            EmployerUserAccountId = employerUserAccountId,
            CandidateProfileId = candidateProfileId,
            JobPostingId = jobPostingId,
            EntitlementUsageEventId = entitlementUsageEventId,
            RevealScope = normalizedScope,
            Reason = normalizedReason,
            IdempotencyKey = normalizedKey,
            RevealedAt = timestamp
        };
    }

    public CandidateContactRevealReadModel ToReadModel(UnlockSource? unlockSource = null) =>
        new(
            Id: Id,
            OrganisationId: OrganisationId,
            EmployerUserAccountId: EmployerUserAccountId,
            CandidateProfileId: CandidateProfileId,
            JobPostingId: JobPostingId,
            EntitlementUsageEventId: EntitlementUsageEventId,
            RevealScope: RevealScope,
            Reason: Reason,
            IdempotencyKey: IdempotencyKey,
            RevealedAt: RevealedAt,
            UnlockSource: unlockSource);

    private static DateTime NormalizeUtcTimestamp(DateTime value, string paramName)
    {
        if (value == default)
            throw new ArgumentException("Timestamp must be supplied.", paramName);

        if (value.Kind == DateTimeKind.Local)
            throw new ArgumentException("Timestamp must be UTC.", paramName);

        return value.Kind == DateTimeKind.Utc
            ? value
            : DateTime.SpecifyKind(value, DateTimeKind.Utc);
    }
}

/// <summary>
/// Product-facing DTO representing an audited contact disclosure without exposing EF entities or raw secrets.
/// </summary>
public sealed record CandidateContactRevealReadModel(
    Guid Id,
    Guid OrganisationId,
    Guid EmployerUserAccountId,
    Guid CandidateProfileId,
    Guid? JobPostingId,
    Guid? EntitlementUsageEventId,
    string RevealScope,
    string Reason,
    string IdempotencyKey,
    DateTime RevealedAt,
    UnlockSource? UnlockSource = null);

/// <summary>
/// Request contract for evaluating and auditing candidate contact disclosure.
/// </summary>
public sealed record CandidateContactRevealAccessRequest(
    Guid OrganisationId,
    Guid EmployerUserAccountId,
    Guid CandidateProfileId,
    string IdempotencyKey,
    CandidateProfile? CandidateProfile = null,
    CandidateConsent? EmployerContactConsent = null,
    OrganisationCandidateUnlock? CandidateUnlock = null,
    Guid? JobPostingId = null,
    Guid? EntitlementUsageEventId = null,
    string? RevealScope = CandidateContactRevealScope.PhoneEmail,
    string? Reason = CandidateContactRevealReason.RecruitmentOutreach,
    string RequiredNoticeVersion = "2026-10",
    bool IsAuthorizedOrganisationMember = true,
    bool IsBlocked = false,
    bool HasCandidateApplied = false,
    bool IsOutsideContactWindow = false,
    bool IsContactAvailable = true,
    bool IsPaidContactRevealEntitled = true);

/// <summary>
/// Deterministic outcome of a candidate contact reveal evaluation and audit operation.
/// </summary>
public sealed record CandidateContactRevealAccessResult(
    bool IsAllowed,
    CandidateContactRevealReadModel? Reveal,
    bool WasAlreadyRevealed = false,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static CandidateContactRevealAccessResult Allowed(
        CandidateContactRevealReadModel reveal,
        bool wasAlreadyRevealed = false) =>
        new(true, reveal, wasAlreadyRevealed, null, null);

    public static CandidateContactRevealAccessResult Denied(
        string errorCode,
        string errorMessage) =>
        new(false, null, false, errorCode, errorMessage);
}

/// <summary>
/// Repository abstraction for persisting and querying <see cref="CandidateContactReveal"/> audit records.
/// </summary>
public interface ICandidateContactRevealRepository
{
    Task<CandidateContactReveal?> GetByIdempotencyKeyAsync(
        Guid organisationId,
        string idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CandidateContactReveal>> GetByOrganisationAndCandidateAsync(
        Guid organisationId,
        Guid candidateProfileId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        CandidateContactReveal reveal,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// In-memory implementation of <see cref="ICandidateContactRevealRepository"/> for deterministic unit testing.
/// </summary>
public sealed class InMemoryCandidateContactRevealRepository : ICandidateContactRevealRepository
{
    private readonly List<CandidateContactReveal> _items = new();

    public IReadOnlyList<CandidateContactReveal> Items => _items;

    public Task<CandidateContactReveal?> GetByIdempotencyKeyAsync(
        Guid organisationId,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        var match = _items.FirstOrDefault(x =>
            x.OrganisationId == organisationId &&
            string.Equals(x.IdempotencyKey, idempotencyKey.Trim(), StringComparison.Ordinal));
        return Task.FromResult(match);
    }

    public Task<IReadOnlyList<CandidateContactReveal>> GetByOrganisationAndCandidateAsync(
        Guid organisationId,
        Guid candidateProfileId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<CandidateContactReveal> matches = _items
            .Where(x => x.OrganisationId == organisationId && x.CandidateProfileId == candidateProfileId)
            .OrderByDescending(x => x.RevealedAt)
            .ToList();
        return Task.FromResult(matches);
    }

    public Task AddAsync(
        CandidateContactReveal reveal,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reveal);

        if (_items.Any(x =>
                x.OrganisationId == reveal.OrganisationId &&
                string.Equals(x.IdempotencyKey, reveal.IdempotencyKey, StringComparison.Ordinal)))
        {
            throw new InvalidOperationException("Duplicate (OrganisationId, IdempotencyKey) is not allowed.");
        }

        _items.Add(reveal);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Domain/application access service that separates candidate contact disclosure from full-profile unlock,
/// enforces candidate privacy/consent/discoverability/block/contact-window rules before commercial access,
/// and records an immutable <see cref="CandidateContactReveal"/> audit trail (who, when, job, reason).
/// </summary>
public sealed class CandidateContactRevealAccessService
{
    private readonly ICandidateContactRevealRepository _repository;
    private readonly TimeProvider _timeProvider;

    public CandidateContactRevealAccessService(
        ICandidateContactRevealRepository repository,
        TimeProvider? timeProvider = null)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<CandidateContactRevealAccessResult> RevealContactAsync(
        CandidateContactRevealAccessRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // 1. Input validation
        if (request.OrganisationId == Guid.Empty)
        {
            return CandidateContactRevealAccessResult.Denied(
                CandidateContactRevealErrorCodes.ValidationFailed,
                "OrganisationId must not be empty.");
        }

        if (request.EmployerUserAccountId == Guid.Empty)
        {
            return CandidateContactRevealAccessResult.Denied(
                CandidateContactRevealErrorCodes.ValidationFailed,
                "EmployerUserAccountId must not be empty.");
        }

        if (request.CandidateProfileId == Guid.Empty)
        {
            return CandidateContactRevealAccessResult.Denied(
                CandidateContactRevealErrorCodes.ValidationFailed,
                "CandidateProfileId must not be empty.");
        }

        if (string.IsNullOrWhiteSpace(request.IdempotencyKey) ||
            request.IdempotencyKey.Trim().Length > CandidateContactReveal.MaxIdempotencyKeyLength)
        {
            return CandidateContactRevealAccessResult.Denied(
                CandidateContactRevealErrorCodes.ValidationFailed,
                "IdempotencyKey is required and must be at most 120 characters.");
        }

        if (request.JobPostingId.HasValue && request.JobPostingId.Value == Guid.Empty)
        {
            return CandidateContactRevealAccessResult.Denied(
                CandidateContactRevealErrorCodes.ValidationFailed,
                "JobPostingId must not be empty when supplied.");
        }

        var scope = string.IsNullOrWhiteSpace(request.RevealScope)
            ? CandidateContactRevealScope.PhoneEmail
            : request.RevealScope.Trim().ToUpperInvariant();

        if (!CandidateContactRevealScope.IsValid(scope))
        {
            return CandidateContactRevealAccessResult.Denied(
                CandidateContactRevealErrorCodes.ValidationFailed,
                "RevealScope is not supported.");
        }

        if (!string.IsNullOrWhiteSpace(request.Reason) &&
            request.Reason.Trim().Length > CandidateContactReveal.MaxReasonLength)
        {
            return CandidateContactRevealAccessResult.Denied(
                CandidateContactRevealErrorCodes.ValidationFailed,
                "Reason exceeds maximum allowed length.");
        }

        // 2. Actor & organisation membership authorization
        if (!request.IsAuthorizedOrganisationMember)
        {
            return CandidateContactRevealAccessResult.Denied(
                CandidateContactRevealErrorCodes.Forbidden,
                "Caller is not an authorised member of the organisation.");
        }

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        // 3. Candidate privacy, discoverability, consent & block checks BEFORE commercial/unlock checks
        if (request.IsBlocked)
        {
            return CandidateContactRevealAccessResult.Denied(
                CandidateContactRevealErrorCodes.ContactRevealNotAllowed,
                "Contact reveal is blocked between candidate and organisation.");
        }

        if (request.CandidateProfile is null)
        {
            return CandidateContactRevealAccessResult.Denied(
                CandidateContactRevealErrorCodes.ContactNotAvailable,
                "Candidate profile is not available.");
        }

        if (request.CandidateProfile.Id != request.CandidateProfileId)
        {
            return CandidateContactRevealAccessResult.Denied(
                CandidateContactRevealErrorCodes.ValidationFailed,
                "CandidateProfile does not match CandidateProfileId.");
        }

        if (request.CandidateProfile.ProfileStatus != CandidateProfileStatus.Active)
        {
            return CandidateContactRevealAccessResult.Denied(
                CandidateContactRevealErrorCodes.ContactNotAvailable,
                "Candidate profile is not active.");
        }

        if (request.CandidateProfile.DiscoverabilityStatus == CandidateDiscoverability.Private)
        {
            return CandidateContactRevealAccessResult.Denied(
                CandidateContactRevealErrorCodes.ContactRevealNotAllowed,
                "Candidate profile discoverability is private.");
        }

        if (request.CandidateProfile.DiscoverabilityStatus == CandidateDiscoverability.AppliedJobsOnly &&
            !request.HasCandidateApplied)
        {
            return CandidateContactRevealAccessResult.Denied(
                CandidateContactRevealErrorCodes.ContactRevealNotAllowed,
                "Candidate only permits access for applied jobs.");
        }

        if (request.EmployerContactConsent is null ||
            request.EmployerContactConsent.CandidateProfileId != request.CandidateProfileId ||
            request.EmployerContactConsent.Purpose != CandidateConsentPurpose.EmployerContact ||
            !request.EmployerContactConsent.IsGrantedFor(request.RequiredNoticeVersion, nowUtc))
        {
            return CandidateContactRevealAccessResult.Denied(
                CandidateContactRevealErrorCodes.ContactRevealNotAllowed,
                "Candidate has not granted active EmployerContact consent.");
        }

        if (request.IsOutsideContactWindow)
        {
            return CandidateContactRevealAccessResult.Denied(
                CandidateContactRevealErrorCodes.OutsideContactWindow,
                "Contact disclosure is outside the permitted contact window.");
        }

        if (!request.IsContactAvailable)
        {
            return CandidateContactRevealAccessResult.Denied(
                CandidateContactRevealErrorCodes.ContactNotAvailable,
                "Candidate contact channels are not available.");
        }

        // 4. Separate full-profile unlock prerequisite check (IW8-070)
        if (request.CandidateUnlock is null ||
            request.CandidateUnlock.OrganisationId != request.OrganisationId ||
            request.CandidateUnlock.CandidateProfileId != request.CandidateProfileId)
        {
            return CandidateContactRevealAccessResult.Denied(
                CandidateContactRevealErrorCodes.ContactRevealNotAllowed,
                "Candidate profile must be unlocked by the organisation before contact can be revealed.");
        }

        // 5. Commercial rule (ADR-003): First five FREE_ALLOWANCE unlocked candidates may reveal contact
        // without consuming another candidate unlock; paid unlocks require active contact reveal entitlement.
        if (request.CandidateUnlock.Source != UnlockSource.FreeAllowance && !request.IsPaidContactRevealEntitled)
        {
            return CandidateContactRevealAccessResult.Denied(
                CandidateContactRevealErrorCodes.ContactRevealNotAllowed,
                "Active plan does not permit additional candidate contact reveals.");
        }

        // 6. Idempotency check on (OrganisationId, IdempotencyKey)
        var normalizedKey = request.IdempotencyKey.Trim();
        var existing = await _repository.GetByIdempotencyKeyAsync(
            request.OrganisationId,
            normalizedKey,
            cancellationToken);

        if (existing is not null)
        {
            return CandidateContactRevealAccessResult.Allowed(
                existing.ToReadModel(request.CandidateUnlock.Source),
                wasAlreadyRevealed: true);
        }

        // 7. Create & persist audited CandidateContactReveal record
        var reveal = CandidateContactReveal.Create(
            organisationId: request.OrganisationId,
            employerUserAccountId: request.EmployerUserAccountId,
            candidateProfileId: request.CandidateProfileId,
            idempotencyKey: normalizedKey,
            jobPostingId: request.JobPostingId,
            entitlementUsageEventId: request.EntitlementUsageEventId,
            revealScope: scope,
            reason: request.Reason,
            revealedAt: nowUtc);

        await _repository.AddAsync(reveal, cancellationToken);

        return CandidateContactRevealAccessResult.Allowed(
            reveal.ToReadModel(request.CandidateUnlock.Source),
            wasAlreadyRevealed: false);
    }
}
