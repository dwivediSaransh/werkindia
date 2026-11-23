namespace IndiaWorks.Domain.E06;

/// <summary>
/// A purpose-scoped candidate consent record. Consent is recorded per purpose and per privacy
/// notice version, so a consent granted under one notice version never counts for another and
/// withdrawing one purpose never disables the others.
///
/// The record keeps the full approved lifecycle timestamps (<see cref="GrantedAt"/>,
/// <see cref="WithdrawnAt"/>, <see cref="ExpiresAt"/>) plus <see cref="CreatedAt"/>/
/// <see cref="UpdatedAt"/> so consent decisions stay auditable. Only
/// <see cref="CandidateConsentStatus.Granted"/> is treated as an active consent, and an expiry
/// in the past always wins over a granted status.
///
/// Consent is a candidate privacy fact: it is evaluated before commercial entitlement, and no
/// payment or plan state may override it. This entity deliberately carries no contact, identity
/// or secret value.
/// </summary>
public sealed class CandidateConsent
{
    private const int MaxNoticeVersionLength = 30;
    private const int MaxSourceLength = 30;

    public Guid Id { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public CandidateProfile? CandidateProfile { get; private set; }

    public CandidateConsentPurpose Purpose { get; private set; }
    public string NoticeVersion { get; private set; } = string.Empty;
    public CandidateConsentStatus Status { get; private set; }

    public DateTime? GrantedAt { get; private set; }
    public DateTime? WithdrawnAt { get; private set; }
    public DateTime? ExpiresAt { get; private set; }

    public string? Source { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private CandidateConsent() { }

    /// <summary>
    /// Creates a <see cref="CandidateConsentStatus.Pending"/> record for a candidate profile.
    /// A new record is never granted implicitly: consent only becomes active through an explicit
    /// candidate action handled by <see cref="Grant"/>.
    /// </summary>
    public static CandidateConsent Create(
        Guid candidateProfileId,
        CandidateConsentPurpose purpose,
        string noticeVersion,
        string? source = null,
        DateTime? expiresAt = null)
    {
        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId must not be empty.", nameof(candidateProfileId));

        if (!Enum.IsDefined(purpose))
            throw new ArgumentOutOfRangeException(nameof(purpose), $"'{purpose}' is not a supported consent purpose.");

        var createdAt = DateTime.UtcNow;

        return new CandidateConsent
        {
            Id = Guid.NewGuid(),
            CandidateProfileId = candidateProfileId,
            Purpose = purpose,
            NoticeVersion = NormaliseNoticeVersion(noticeVersion, nameof(noticeVersion)),
            Status = CandidateConsentStatus.Pending,
            GrantedAt = null,
            WithdrawnAt = null,
            ExpiresAt = ValidateTimestamp(expiresAt, nameof(expiresAt)),
            Source = NormaliseSource(source, nameof(source)),
            CreatedAt = createdAt,
            UpdatedAt = null
        };
    }

    /// <summary>
    /// Records an explicit grant of consent for this purpose and notice version. A grant must not
    /// be recorded after the consent has already expired.
    /// </summary>
    public void Grant(DateTime grantedAt)
    {
        var timestamp = RequireTimestamp(grantedAt, nameof(grantedAt));

        if (ExpiresAt.HasValue && timestamp >= ExpiresAt.Value)
            throw new ArgumentException("Consent cannot be granted at or after its expiry timestamp.", nameof(grantedAt));

        Status = CandidateConsentStatus.Granted;
        GrantedAt = timestamp;
        WithdrawnAt = null;
        Touch(timestamp);
    }

    /// <summary>
    /// Withdraws consent for this purpose. Withdrawal is always allowed for a granted consent and
    /// is idempotent for an already withdrawn record. The original grant timestamp is preserved.
    /// </summary>
    public void Withdraw(DateTime withdrawnAt)
    {
        var timestamp = RequireTimestamp(withdrawnAt, nameof(withdrawnAt));

        if (GrantedAt.HasValue && timestamp < GrantedAt.Value)
            throw new ArgumentException("Consent cannot be withdrawn before it was granted.", nameof(withdrawnAt));

        if (Status == CandidateConsentStatus.Withdrawn)
        {
            Touch(timestamp);
            return;
        }

        Status = CandidateConsentStatus.Withdrawn;
        WithdrawnAt = timestamp;
        Touch(timestamp);
    }

    /// <summary>
    /// Marks the consent as expired. Expiry only applies to a record that carries an expiry
    /// timestamp and is never earlier than the original grant.
    /// </summary>
    public void Expire(DateTime expiredAt)
    {
        var timestamp = RequireTimestamp(expiredAt, nameof(expiredAt));

        if (!ExpiresAt.HasValue)
            throw new InvalidOperationException("Consent has no expiry timestamp and cannot expire.");

        if (GrantedAt.HasValue && timestamp < GrantedAt.Value)
            throw new ArgumentException("Consent cannot expire before it was granted.", nameof(expiredAt));

        Status = CandidateConsentStatus.Expired;
        Touch(timestamp);
    }

    /// <summary>
    /// Sets or clears the consent expiry. An expiry that is not after the existing grant
    /// timestamp is rejected so the record can never hold a contradictory lifecycle.
    /// </summary>
    public void SetExpiry(DateTime? expiresAt)
    {
        var timestamp = ValidateTimestamp(expiresAt, nameof(expiresAt));

        if (timestamp.HasValue && GrantedAt.HasValue && timestamp.Value <= GrantedAt.Value)
            throw new ArgumentException("Consent expiry must be after the grant timestamp.", nameof(expiresAt));

        ExpiresAt = timestamp;
        Touch(DateTime.UtcNow);
    }

    /// <summary>
    /// True only when this record is an active consent for the requested notice version at the
    /// supplied instant. Status, notice version and the expiry timestamp are all evaluated, so a
    /// stale notice version or a lapsed expiry can never be treated as active consent.
    /// </summary>
    public bool IsGrantedFor(string noticeVersion, DateTime atUtc)
    {
        var requiredVersion = NormaliseNoticeVersion(noticeVersion, nameof(noticeVersion));
        var instant = RequireTimestamp(atUtc, nameof(atUtc));

        if (Status != CandidateConsentStatus.Granted)
            return false;

        if (!string.Equals(NoticeVersion, requiredVersion, StringComparison.OrdinalIgnoreCase))
            return false;

        if (!GrantedAt.HasValue || GrantedAt.Value > instant)
            return false;

        return !ExpiresAt.HasValue || ExpiresAt.Value > instant;
    }

    private static string NormaliseNoticeVersion(string noticeVersion, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(noticeVersion, parameterName);

        var trimmed = noticeVersion.Trim();
        if (trimmed.Length > MaxNoticeVersionLength)
            throw new ArgumentOutOfRangeException(parameterName, $"Notice version must be at most {MaxNoticeVersionLength} characters.");

        return trimmed;
    }

    private static string? NormaliseSource(string? source, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(source))
            return null;

        var trimmed = source.Trim();
        if (trimmed.Length > MaxSourceLength)
            throw new ArgumentOutOfRangeException(parameterName, $"Source must be at most {MaxSourceLength} characters.");

        return trimmed;
    }

    private static DateTime RequireTimestamp(DateTime value, string parameterName)
    {
        if (value == default)
            throw new ArgumentException("Timestamp must be supplied.", parameterName);

        return ValidateTimestamp(value, parameterName)!.Value;
    }

    private static DateTime? ValidateTimestamp(DateTime? value, string parameterName)
    {
        if (!value.HasValue)
            return null;

        if (value.Value.Kind == DateTimeKind.Local)
            throw new ArgumentException("Timestamp must be UTC.", parameterName);

        return value.Value.Kind == DateTimeKind.Utc
            ? value
            : DateTime.SpecifyKind(value.Value, DateTimeKind.Utc);
    }

    private void Touch(DateTime timestamp) => UpdatedAt = timestamp;
}
