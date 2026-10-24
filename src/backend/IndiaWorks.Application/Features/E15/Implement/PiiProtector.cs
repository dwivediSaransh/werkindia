using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E15.Implement;

/// <summary>
/// Production implementation of <see cref="IPiiProtector"/> providing:
/// - Deterministic/authenticated AES-256-GCM encryption at rest.
/// - Display masking for phone, email, and government identifiers.
/// - Boundary log redaction to prevent accidental PII leakage in structured logs.
/// </summary>
public sealed class PiiProtector : IPiiProtector
{
    private readonly byte[] _key;
    private readonly ILogger<PiiProtector> _logger;

    private static readonly Regex EmailRegex = new(
        @"[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}",
        RegexOptions.Compiled);

    private static readonly Regex IndianPhoneRegex = new(
        @"(?:\+91[-\s]?)?[6-9]\d{9}",
        RegexOptions.Compiled);

    private static readonly Regex AadhaarRegex = new(
        @"\b\d{4}[-\s]?\d{4}[-\s]?\d{4}\b",
        RegexOptions.Compiled);

    private static readonly Regex PanRegex = new(
        @"\b[A-Z]{5}[0-9]{4}[A-Z]\b",
        RegexOptions.Compiled);

    private static readonly Regex JwtRegex = new(
        @"Bearer\s+[A-Za-z0-9\-_]+\.[A-Za-z0-9\-_]+\.[A-Za-z0-9\-_]+",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex OtpRegex = new(
        @"\b(otp|passcode|secret)[\s:=]+(\d{4,8})\b",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public PiiProtector(
        IConfiguration configuration,
        ILogger<PiiProtector> logger)
    {
        _logger = logger;

        var configuredKey = configuration["IndiaWorks:PiiEncryptionKey"]
            ?? configuration["PII_ENCRYPTION_KEY"];

        if (!string.IsNullOrWhiteSpace(configuredKey))
        {
            try
            {
                var raw = Convert.FromBase64String(configuredKey);
                if (raw.Length == 32)
                {
                    _key = raw;
                }
                else
                {
                    _key = SHA256.HashData(raw);
                }
            }
            catch (FormatException)
            {
                _key = SHA256.HashData(Encoding.UTF8.GetBytes(configuredKey));
            }
        }
        else
        {
            // Deterministic default key for development / test baseline
            _key = SHA256.HashData(Encoding.UTF8.GetBytes("IndiaWorks.UnifiedSaaS.PiiEncryptionKey.2026"));
        }
    }

    public string MaskPhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return string.Empty;
        }

        var trimmed = phone.Trim();
        var digitsOnly = Regex.Replace(trimmed, @"\D", "");

        if (digitsOnly.Length < 4)
        {
            return new string('*', trimmed.Length);
        }

        var last4 = digitsOnly[^4..];
        var prefix = trimmed.StartsWith("+91", StringComparison.Ordinal) ? "+91 " : "";

        return $"{prefix}******{last4}";
    }

    public string MaskEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return string.Empty;
        }

        var trimmed = email.Trim();
        var atIndex = trimmed.IndexOf('@');
        if (atIndex <= 0 || atIndex == trimmed.Length - 1)
        {
            return "***";
        }

        var localPart = trimmed[..atIndex];
        var domainPart = trimmed[atIndex..];

        string maskedLocal;
        if (localPart.Length == 1)
        {
            maskedLocal = "*";
        }
        else if (localPart.Length == 2)
        {
            maskedLocal = $"{localPart[0]}*";
        }
        else
        {
            maskedLocal = $"{localPart[0]}***{localPart[^1]}";
        }

        return $"{maskedLocal}{domainPart}";
    }

    public string MaskCredential(string? identifier, string credentialType)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            return string.Empty;
        }

        var trimmed = identifier.Trim();
        var normalizedType = credentialType?.Trim().ToUpperInvariant() ?? "DEFAULT";

        return normalizedType switch
        {
            "AADHAAR" => MaskAadhaar(trimmed),
            "PAN" => MaskPan(trimmed),
            "PASSPORT" => MaskPassport(trimmed),
            _ => MaskGeneric(trimmed)
        };
    }

    private static string MaskAadhaar(string aadhaar)
    {
        var digits = Regex.Replace(aadhaar, @"\D", "");
        if (digits.Length == 12)
        {
            return $"XXXX-XXXX-{digits[^4..]}";
        }

        return MaskGeneric(aadhaar);
    }

    private static string MaskPan(string pan)
    {
        var cleaned = pan.Replace(" ", "").ToUpperInvariant();
        if (cleaned.Length == 10)
        {
            return $"{cleaned[..5]}****{cleaned[^1]}";
        }

        return MaskGeneric(pan);
    }

    private static string MaskPassport(string passport)
    {
        var cleaned = passport.Replace(" ", "").ToUpperInvariant();
        if (cleaned.Length >= 6)
        {
            return $"{cleaned[0]}****{cleaned[^3..]}";
        }

        return MaskGeneric(passport);
    }

    private static string MaskGeneric(string value)
    {
        if (value.Length <= 4)
        {
            return new string('*', value.Length);
        }

        return $"****{value[^4..]}";
    }

    public string RedactLogString(string? message)
    {
        if (string.IsNullOrEmpty(message))
        {
            return string.Empty;
        }

        var redacted = EmailRegex.Replace(message, "[REDACTED_EMAIL]");
        redacted = IndianPhoneRegex.Replace(redacted, "[REDACTED_PHONE]");
        redacted = AadhaarRegex.Replace(redacted, "[REDACTED_AADHAAR]");
        redacted = PanRegex.Replace(redacted, "[REDACTED_PAN]");
        redacted = JwtRegex.Replace(redacted, "Bearer [REDACTED_TOKEN]");
        redacted = OtpRegex.Replace(redacted, "$1=[REDACTED_OTP]");

        return redacted;
    }

    public string Encrypt(string plainText)
    {
        if (plainText is null)
        {
            throw new ArgumentNullException(nameof(plainText));
        }

        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var nonce = new byte[AesGcm.NonceByteSizes.MaxSize]; // 12 bytes
        RandomNumberGenerator.Fill(nonce);

        var cipherBytes = new byte[plainBytes.Length];
        var tag = new byte[AesGcm.TagByteSizes.MaxSize]; // 16 bytes

        using var aesGcm = new AesGcm(_key, AesGcm.TagByteSizes.MaxSize);
        aesGcm.Encrypt(nonce, plainBytes, cipherBytes, tag);

        // Combined: [12 bytes nonce | 16 bytes tag | N bytes ciphertext]
        var combined = new byte[nonce.Length + tag.Length + cipherBytes.Length];
        Buffer.BlockCopy(nonce, 0, combined, 0, nonce.Length);
        Buffer.BlockCopy(tag, 0, combined, nonce.Length, tag.Length);
        Buffer.BlockCopy(cipherBytes, 0, combined, nonce.Length + tag.Length, cipherBytes.Length);

        return Convert.ToBase64String(combined);
    }

    public string Decrypt(string cipherText)
    {
        if (string.IsNullOrWhiteSpace(cipherText))
        {
            throw new ArgumentException("Cipher text must not be empty.", nameof(cipherText));
        }

        byte[] combined;
        try
        {
            combined = Convert.FromBase64String(cipherText);
        }
        catch (FormatException ex)
        {
            _logger.LogWarning(ex, "Failed to base64 decode cipher text.");
            throw new PiiDecryptionException("Malformed cipher text format.", ex);
        }

        var nonceSize = AesGcm.NonceByteSizes.MaxSize;
        var tagSize = AesGcm.TagByteSizes.MaxSize;

        if (combined.Length < nonceSize + tagSize)
        {
            throw new PiiDecryptionException("Cipher text payload is too short to contain nonce and authentication tag.");
        }

        var nonce = new byte[nonceSize];
        var tag = new byte[tagSize];
        var cipherBytesLength = combined.Length - nonceSize - tagSize;
        var cipherBytes = new byte[cipherBytesLength];

        Buffer.BlockCopy(combined, 0, nonce, 0, nonceSize);
        Buffer.BlockCopy(combined, nonceSize, tag, 0, tagSize);
        Buffer.BlockCopy(combined, nonceSize + tagSize, cipherBytes, 0, cipherBytesLength);

        var plainBytes = new byte[cipherBytesLength];
        try
        {
            using var aesGcm = new AesGcm(_key, AesGcm.TagByteSizes.MaxSize);
            aesGcm.Decrypt(nonce, cipherBytes, tag, plainBytes);
        }
        catch (CryptographicException ex)
        {
            _logger.LogWarning("Authentication tag verification failed during PII decryption.");
            throw new PiiDecryptionException("Authentication tag verification failed: cipher text was tampered or invalid.", ex);
        }

        return Encoding.UTF8.GetString(plainBytes);
    }
}
