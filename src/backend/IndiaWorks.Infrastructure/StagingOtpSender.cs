using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IndiaWorks.Application.Features.E01.Create;
using Microsoft.Extensions.Configuration;

namespace IndiaWorks.Infrastructure;

/// <summary>Private staging delivery adapter. Its directory must be outside the web root with operator/API-only ACLs.</summary>
public sealed class StagingOtpSender(IConfiguration configuration) : IOtpSender
{
    public async Task<OtpSendResult> SendAsync(OtpSendRequest request, CancellationToken cancellationToken = default)
    {
        var directory = configuration["IndiaWorks:StagingOtp:Directory"];
        var allowedHash = configuration["IndiaWorks:StagingOtp:RecipientSha256"];
        // Explicit, bounded hashes only; an invalid allowlist fails closed.
        var recipients = (allowedHash ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var validAllowlist = recipients.Length is > 0 and <= 16 && recipients.All(value => value.Length == 64 && value.All(Uri.IsHexDigit));
        var recipientHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request.NormalizedIdentifier.Trim().ToLowerInvariant())));
        if (request.Channel != OtpChannel.Email || string.IsNullOrWhiteSpace(request.Code) ||
            string.IsNullOrWhiteSpace(directory) || !Path.IsPathFullyQualified(directory) ||
            !Directory.Exists(directory) || !validAllowlist || !recipients.Contains(recipientHash, StringComparer.OrdinalIgnoreCase))
        {
            return new(false, "OTP_PROVIDER_NOT_CONFIGURED", DateTime.UtcNow);
        }

        var destination = Path.Combine(directory, request.AccountId.ToString("N") + ".json");
        var pending = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllTextAsync(pending, JsonSerializer.Serialize(new { request.Code, CreatedAt = DateTime.UtcNow }), cancellationToken);
            File.Move(pending, destination, overwrite: true);
        }
        finally
        {
            if (File.Exists(pending)) File.Delete(pending);
        }
        return new(true, "staging-private-delivery", DateTime.UtcNow);
    }
}
