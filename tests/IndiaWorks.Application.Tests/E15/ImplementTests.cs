using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E15.Implement;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace IndiaWorks.Application.Tests.E15;

public sealed class ImplementTests
{
    private readonly IConfiguration _config;
    private readonly PiiProtector _protector;
    private readonly EnvironmentSecretProvider _secretProvider;

    public ImplementTests()
    {
        var inMemory = new Dictionary<string, string?>
        {
            ["IndiaWorks:PiiEncryptionKey"] = Convert.ToBase64String(new byte[32] {
                1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16,
                17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32
            }),
            ["Database:Password"] = "SuperSecretDbPassword123!",
            ["Payment:ApiKey"] = "rzp_live_testapikey999"
        };

        _config = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemory)
            .Build();

        _protector = new PiiProtector(_config, NullLogger<PiiProtector>.Instance);
        _secretProvider = new EnvironmentSecretProvider(_config, NullLogger<EnvironmentSecretProvider>.Instance);
    }

    [Theory]
    [InlineData("+919876543210", "+91 ******3210")]
    [InlineData("+91 98765 43210", "+91 ******3210")]
    [InlineData("9876543210", "******3210")]
    [InlineData("9123456789", "******6789")]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    public void MaskPhone_StandardAndEdgeCases_MasksDecisively(string? input, string expected)
    {
        var masked = _protector.MaskPhone(input);
        Assert.Equal(expected, masked);
    }

    [Theory]
    [InlineData("rahul.sharma@example.com", "r***a@example.com")]
    [InlineData("candidate@indiaworks.in", "c***e@indiaworks.in")]
    [InlineData("ab@domain.com", "a*@domain.com")]
    [InlineData("a@domain.com", "*@domain.com")]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("not-an-email", "***")]
    public void MaskEmail_StandardAndEdgeCases_MasksDecisively(string? input, string expected)
    {
        var masked = _protector.MaskEmail(input);
        Assert.Equal(expected, masked);
    }

    [Theory]
    [InlineData("1234 5678 9012", "AADHAAR", "XXXX-XXXX-9012")]
    [InlineData("123456789012", "aadhaar", "XXXX-XXXX-9012")]
    [InlineData("ABCDE1234F", "PAN", "ABCDE****F")]
    [InlineData("abcde1234f", "pan", "ABCDE****F")]
    [InlineData("Z1234567", "PASSPORT", "Z****567")]
    [InlineData("000123456789", "BANK_ACCOUNT", "****6789")]
    [InlineData(null, "AADHAAR", "")]
    public void MaskCredential_DifferentTypes_MasksSensitiveSegments(string? input, string type, string expected)
    {
        var masked = _protector.MaskCredential(input, type);
        Assert.Equal(expected, masked);
    }

    [Fact]
    public void Encrypt_And_Decrypt_RoundTrips_SensitivePlainText()
    {
        var original = "Candidate sensitive Aadhaar: 1234-5678-9012 and Phone: +919876543210";

        var cipherText = _protector.Encrypt(original);
        Assert.NotNull(cipherText);
        Assert.NotEqual(original, cipherText);

        var decrypted = _protector.Decrypt(cipherText);
        Assert.Equal(original, decrypted);
    }

    [Fact]
    public void Encrypt_SameText_Twice_Produces_Different_CipherTexts()
    {
        var text = "Sensitive secret data";

        var cipher1 = _protector.Encrypt(text);
        var cipher2 = _protector.Encrypt(text);

        Assert.NotEqual(cipher1, cipher2); // Random nonces ensure semantic security
        Assert.Equal(text, _protector.Decrypt(cipher1));
        Assert.Equal(text, _protector.Decrypt(cipher2));
    }

    [Fact]
    public void Decrypt_Tampered_CipherBytes_Throws_PiiDecryptionException()
    {
        var cipherText = _protector.Encrypt("Confidential data payload");
        var rawBytes = Convert.FromBase64String(cipherText);

        // Tamper with the ciphertext/tag bytes
        rawBytes[^1] ^= 0xFF;
        var tamperedCipher = Convert.ToBase64String(rawBytes);

        var ex = Assert.Throws<PiiDecryptionException>(() => _protector.Decrypt(tamperedCipher));
        Assert.Equal("DECRYPTION_FAILED", ex.ErrorCode);
    }

    [Fact]
    public void Decrypt_MalformedBase64_Throws_PiiDecryptionException()
    {
        var ex = Assert.Throws<PiiDecryptionException>(() => _protector.Decrypt("Not-Valid-Base-64-%%$#"));
        Assert.Equal("DECRYPTION_FAILED", ex.ErrorCode);
    }

    [Fact]
    public async Task SecretProvider_Loads_Configured_Secrets()
    {
        var secret = await _secretProvider.GetRequiredSecretAsync("Database:Password");
        Assert.Equal("SuperSecretDbPassword123!", secret);

        var apiKey = await _secretProvider.GetSecretAsync("Payment:ApiKey");
        Assert.Equal("rzp_live_testapikey999", apiKey);
    }

    [Fact]
    public async Task SecretProvider_MissingSecret_Throws_SecretNotFoundException()
    {
        var ex = await Assert.ThrowsAsync<SecretNotFoundException>(() =>
            _secretProvider.GetRequiredSecretAsync("NonExistent:SecretKey"));

        Assert.Equal("SECRET_NOT_FOUND", ex.ErrorCode);
        Assert.Equal("NonExistent:SecretKey", ex.Key);
    }

    [Fact]
    public void RedactLogString_Removes_Sensitive_Identifiers_From_Logs()
    {
        var logMessage = "User rahul.sharma@example.com requested login with phone 9876543210 and OTP: 483921 using Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxMjM0NTY3ODkwIiwibmFtZSI6IkpvaG4gRG9lIn0.SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_adQssw5c. PAN ABCDE1234F verified.";

        var redacted = _protector.RedactLogString(logMessage);

        Assert.DoesNotContain("rahul.sharma@example.com", redacted);
        Assert.DoesNotContain("9876543210", redacted);
        Assert.DoesNotContain("483921", redacted);
        Assert.DoesNotContain("ABCDE1234F", redacted);
        Assert.DoesNotContain("SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_adQssw5c", redacted);

        Assert.Contains("[REDACTED_EMAIL]", redacted);
        Assert.Contains("[REDACTED_PHONE]", redacted);
        Assert.Contains("[REDACTED_OTP]", redacted);
        Assert.Contains("[REDACTED_PAN]", redacted);
        Assert.Contains("Bearer [REDACTED_TOKEN]", redacted);
    }
}
