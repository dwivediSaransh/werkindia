namespace IndiaWorks.Application.Features.E15.Implement;

/// <summary>
/// Contract for masking, redacting, and encrypting sensitive personally identifiable information (PII)
/// such as candidate phone numbers, email addresses, government credentials, and application log outputs.
/// </summary>
public interface IPiiProtector
{
    /// <summary>
    /// Masks a phone number for display and non-privileged APIs (e.g., +91 98765 43210 -> +91 ******3210).
    /// </summary>
    string MaskPhone(string? phone);

    /// <summary>
    /// Masks an email address for display and non-privileged APIs (e.g., rahul.sharma@example.com -> r***a@example.com).
    /// </summary>
    string MaskEmail(string? email);

    /// <summary>
    /// Masks government/financial credentials (e.g. Aadhaar: XXXX-XXXX-1234, PAN: ABCDE****F).
    /// </summary>
    string MaskCredential(string? identifier, string credentialType);

    /// <summary>
    /// Redacts raw PII, OTPs, tokens, and credentials from log strings to protect application log boundaries.
    /// </summary>
    string RedactLogString(string? message);

    /// <summary>
    /// Encrypts sensitive text at rest using authenticated AES-256-GCM.
    /// </summary>
    string Encrypt(string plainText);

    /// <summary>
    /// Decrypts authenticated cipher text produced by <see cref="Encrypt"/>.
    /// Throws <see cref="PiiDecryptionException"/> if cipher text is malformed or tampered.
    /// </summary>
    string Decrypt(string cipherText);
}

public sealed class PiiDecryptionException : System.Exception
{
    public const string StableErrorCode = "DECRYPTION_FAILED";

    public string ErrorCode => StableErrorCode;

    public PiiDecryptionException(string message, System.Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
