using System;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;

namespace IndiaWorks.Domain.E06;

/// <summary>
/// A professional credential held by a candidate profile, referencing the canonical
/// E03 CredentialType taxonomy, with issuer, issue/expiry dates and the E02
/// verification lifecycle.
///
/// A candidate may hold the same credential type more than once (for example licences
/// issued by different authorities), so a record is identified by its own key rather
/// than a composite profile/type key. The raw credential number is never stored: only
/// an encrypted value, a hash used for duplicate detection/verification and an optional
/// masked display value, mirroring the approved protected-identifier pattern.
/// </summary>
public sealed class CandidateCredential
{
    private const int IssuerMaxLength = 200;
    private const int MaskedDisplayMaxLength = 50;
    private const int CredentialNumberHashLength = 32;

    public Guid Id { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public CandidateProfile? CandidateProfile { get; private set; }

    public long CredentialTypeId { get; private set; }
    public CredentialType? CredentialType { get; private set; }

    public string? Issuer { get; private set; }
    public byte[]? CredentialNumberEncrypted { get; private set; }
    public byte[]? CredentialNumberHash { get; private set; }
    public string? MaskedDisplay { get; private set; }
    public DateOnly? IssueDate { get; private set; }
    public DateOnly? ExpiryDate { get; private set; }
    public VerificationStatus VerificationStatus { get; private set; }
    public DateTime? VerifiedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private CandidateCredential() { }

    public static CandidateCredential Create(
        Guid candidateProfileId,
        long credentialTypeId,
        string? issuer = null,
        DateOnly? issueDate = null,
        DateOnly? expiryDate = null,
        VerificationStatus verificationStatus = VerificationStatus.Unverified)
    {
        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId must not be empty.", nameof(candidateProfileId));

        if (credentialTypeId <= 0)
            throw new ArgumentOutOfRangeException(nameof(credentialTypeId), "CredentialTypeId must be a positive taxonomy credential type id.");

        var normalisedIssuer = NormaliseIssuer(issuer, nameof(issuer));
        ValidateDateRange(issueDate, expiryDate, nameof(expiryDate));

        var now = DateTime.UtcNow;

        return new CandidateCredential
        {
            Id = Guid.NewGuid(),
            CandidateProfileId = candidateProfileId,
            CredentialTypeId = credentialTypeId,
            Issuer = normalisedIssuer,
            IssueDate = issueDate,
            ExpiryDate = expiryDate,
            VerificationStatus = verificationStatus,
            VerifiedAt = verificationStatus == VerificationStatus.Verified ? now : null,
            CreatedAt = now,
            UpdatedAt = null
        };
    }

    /// <summary>
    /// True when the credential carries an expiry date that falls before <paramref name="asOf"/>.
    /// A credential without an expiry date never expires.
    /// </summary>
    public bool IsExpired(DateOnly asOf) => ExpiryDate.HasValue && ExpiryDate.Value < asOf;

    public void SetIssuer(string? issuer)
    {
        Issuer = NormaliseIssuer(issuer, nameof(issuer));
        Touch();
    }

    public void SetDates(DateOnly? issueDate, DateOnly? expiryDate)
    {
        // Validate before mutating so a rejected range cannot leave the record partially updated.
        ValidateDateRange(issueDate, expiryDate, nameof(expiryDate));

        IssueDate = issueDate;
        ExpiryDate = expiryDate;
        Touch();
    }

    public void SetVerificationStatus(VerificationStatus status)
    {
        VerificationStatus = status;

        // VerifiedAt records when verification actually succeeded; any other status clears it.
        if (status != VerificationStatus.Verified)
            VerifiedAt = null;

        Touch();
    }

    public void MarkVerified(DateTime? verifiedAt = null)
    {
        VerificationStatus = VerificationStatus.Verified;
        VerifiedAt = verifiedAt ?? DateTime.UtcNow;
        Touch();
    }

    /// <summary>
    /// Stores the protected credential number. Only the hash is mandatory; the encrypted
    /// value and masked display are optional. The plaintext number is never accepted.
    /// </summary>
    public void SetProtectedNumber(byte[] hash, byte[]? encryptedValue = null, string? maskedDisplay = null)
    {
        if (hash is null || hash.Length == 0)
            throw new ArgumentException("CredentialNumberHash must not be empty.", nameof(hash));

        if (hash.Length != CredentialNumberHashLength)
            throw new ArgumentOutOfRangeException(nameof(hash), $"CredentialNumberHash must be exactly {CredentialNumberHashLength} bytes.");

        CredentialNumberHash = hash;
        CredentialNumberEncrypted = encryptedValue;
        MaskedDisplay = NormaliseMaskedDisplay(maskedDisplay, nameof(maskedDisplay));
        Touch();
    }

    public void ClearProtectedNumber()
    {
        CredentialNumberHash = null;
        CredentialNumberEncrypted = null;
        MaskedDisplay = null;
        Touch();
    }

    private static string? NormaliseIssuer(string? issuer, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(issuer))
            return null;

        var trimmed = issuer.Trim();
        if (trimmed.Length > IssuerMaxLength)
            throw new ArgumentOutOfRangeException(parameterName, $"Issuer must be at most {IssuerMaxLength} characters.");

        return trimmed;
    }

    private static string? NormaliseMaskedDisplay(string? maskedDisplay, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(maskedDisplay))
            return null;

        var trimmed = maskedDisplay.Trim();
        if (trimmed.Length > MaskedDisplayMaxLength)
            throw new ArgumentOutOfRangeException(parameterName, $"MaskedDisplay must be at most {MaskedDisplayMaxLength} characters.");

        return trimmed;
    }

    private static void ValidateDateRange(DateOnly? issueDate, DateOnly? expiryDate, string parameterName)
    {
        if (issueDate.HasValue && expiryDate.HasValue && expiryDate.Value < issueDate.Value)
            throw new ArgumentOutOfRangeException(parameterName, "ExpiryDate must not be earlier than IssueDate.");
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}
