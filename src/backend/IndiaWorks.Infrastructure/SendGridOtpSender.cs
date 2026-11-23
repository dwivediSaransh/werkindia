using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using IndiaWorks.Application.Features.E01.Create;
using Microsoft.Extensions.Configuration;

namespace IndiaWorks.Infrastructure;

/// <summary>Explicit email transport; unsupported channels and missing configuration fail closed.</summary>
public sealed class SendGridOtpSender(HttpClient http, IConfiguration configuration) : IOtpSender
{
    public async Task<OtpSendResult> SendAsync(OtpSendRequest request, CancellationToken cancellationToken = default)
    {
        var options = configuration.GetSection("IndiaWorks:Otp");
        var key = options["ApiKey"];
        var sender = options["FromEmail"];
        var recipient = request.NormalizedIdentifier.Trim().ToLowerInvariant();
        var restricted = !string.Equals(options["RestrictRecipients"], "false", StringComparison.OrdinalIgnoreCase);
        var allowed = (options["AllowedRecipientSha256"] ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(recipient)));
        if (options["Provider"] != "SendGrid" || request.Channel != OtpChannel.Email ||
            string.IsNullOrWhiteSpace(key) || !System.Net.Mail.MailAddress.TryCreate(sender, out _) ||
            !System.Net.Mail.MailAddress.TryCreate(recipient, out _) ||
            request.Code is not { Length: >= 4 and <= 10 } || !request.Code.All(char.IsAsciiDigit) ||
            (restricted && (allowed.Length is 0 or > 16 || allowed.Any(x => x.Length != 64 || !x.All(Uri.IsHexDigit)) || !allowed.Contains(hash, StringComparer.OrdinalIgnoreCase))))
            return new(false, "OTP_PROVIDER_NOT_CONFIGURED", DateTime.UtcNow);

        using var message = new HttpRequestMessage(HttpMethod.Post, "https://api.sendgrid.com/v3/mail/send");
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        message.Content = JsonContent.Create(new
        {
            personalizations = new[] { new { to = new[] { new { email = recipient } } } },
            from = new { email = sender, name = "IndiaWorks" },
            subject = "Your IndiaWorks sign-in code",
            content = new[] { new { type = "text/plain", value = $"Your IndiaWorks code is {request.Code}.\n\nIt expires shortly. Do not share it. If you did not request this code, ignore this email." } }
        });
        try
        {
            using var response = await http.SendAsync(message, cancellationToken);
            return new(response.StatusCode == HttpStatusCode.Accepted,
                response.StatusCode == HttpStatusCode.Accepted ? "email-provider-accepted" : "OTP_DELIVERY_FAILED", DateTime.UtcNow);
        }
        catch (HttpRequestException) { return new(false, "OTP_DELIVERY_FAILED", DateTime.UtcNow); }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested) { return new(false, "OTP_DELIVERY_FAILED", DateTime.UtcNow); }
    }
}
