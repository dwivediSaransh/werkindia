namespace IndiaWorks.Domain.E16;

/// <summary>
/// Consent recorded against an acquisition lead. Marketing is deliberately separate from
/// application follow-up, and each record is scoped to a privacy-notice version so consent
/// granted under one text never counts for another. The record carries no contact value.
/// </summary>
public sealed class AcquisitionLeadConsent
{
    private const int MaxNoticeVersionLength = 30;
    private const int MaxSourceLength = 30;

    public Guid Id { get; private set; }
    public Guid LeadId { get; private set; }
    public AcquisitionConsentPurpose Purpose { get; private set; }
    public string NoticeVersion { get; private set; } = string.Empty;
    public AcquisitionConsentStatus Status { get; private set; }

    public DateTime? GrantedAt { get; private set; }
    public DateTime? WithdrawnAt { get; private set; }
    public DateTime? ExpiresAt { get; private set; }

    public string? Source { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private AcquisitionLeadConsent()
    {
    }

    public static AcquisitionLeadConsent Create(
        Guid leadId,
        AcquisitionConsentPurpose purpose,
        string noticeVersion,
        string? source = null,
        DateTime? now = null)
    {
        if (leadId == Guid.Empty)
            throw new ArgumentException("LeadId must not be empty.", nameof(leadId));
        if (!Enum.IsDefined(purpose))
            throw new ArgumentOutOfRangeException(nameof(purpose), $"'{purpose}' is not a supported consent purpose.");

        var createdAt = now ?? DateTime.UtcNow;
        return new AcquisitionLeadConsent
        {
            Id = Guid.NewGuid(),
            LeadId = leadId,
            Purpose = purpose,
            NoticeVersion = NormaliseNoticeVersion(noticeVersion, nameof(noticeVersion)),
            Status = AcquisitionConsentStatus.Pending,
            GrantedAt = null,
            WithdrawnAt = null,
            ExpiresAt = null,
            Source = NormaliseSource(source, nameof(source)),
            CreatedAt = createdAt,
            UpdatedAt = null
        };
    }

    public void Grant(DateTime grantedAt)
    {
        var timestamp = RequireTimestamp(grantedAt, nameof(grantedAt));
        if (ExpiresAt.HasValue && timestamp >= ExpiresAt.Value)
            throw new ArgumentException("Consent cannot be granted at or after its expiry timestamp.", nameof(grantedAt));

        Status = AcquisitionConsentStatus.Granted;
        GrantedAt = timestamp;
        WithdrawnAt = null;
        Touch(timestamp);
    }

    public void Withdraw(DateTime withdrawnAt)
    {
        var timestamp = RequireTimestamp(withdrawnAt, nameof(withdrawnAt));
        if (GrantedAt.HasValue && timestamp < GrantedAt.Value)
            throw new ArgumentException("Consent cannot be withdrawn before it was granted.", nameof(withdrawnAt));

        if (Status == AcquisitionConsentStatus.Withdrawn)
        {
            Touch(timestamp);
            return;
        }

        Status = AcquisitionConsentStatus.Withdrawn;
        WithdrawnAt = timestamp;
        Touch(timestamp);
    }

    public void Expire(DateTime expiredAt)
    {
        var timestamp = RequireTimestamp(expiredAt, nameof(expiredAt));
        if (!ExpiresAt.HasValue)
            throw new InvalidOperationException("Consent has no expiry timestamp and cannot expire.");
        if (GrantedAt.HasValue && timestamp < GrantedAt.Value)
            throw new ArgumentException("Consent cannot expire before it was granted.", nameof(expiredAt));

        Status = AcquisitionConsentStatus.Expired;
        Touch(timestamp);
    }

    public bool IsGrantedFor(DateTime atUtc)
    {
        var instant = RequireTimestamp(atUtc, nameof(atUtc));
        if (Status != AcquisitionConsentStatus.Granted)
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
        if (value.Kind == DateTimeKind.Local)
            throw new ArgumentException("Timestamp must be UTC.", parameterName);
        return value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
    }

    private void Touch(DateTime timestamp) => UpdatedAt = timestamp;
}
