using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IndiaWorks.Application.Features.E01.Create;
using IndiaWorks.Domain.E01;
using IndiaWorks.Infrastructure;
using Microsoft.Extensions.Configuration;

namespace IndiaWorks.Application.Tests.E01;
public sealed class SendGridOtpSenderTests
{
    private sealed class Handler(int status) : HttpMessageHandler
    {
        public int Calls;
        public string? Payload;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls++;
            Assert.Equal("https://api.sendgrid.com/v3/mail/send", request.RequestUri!.ToString());
            Payload = await request.Content!.ReadAsStringAsync(ct);
            return new HttpResponseMessage((HttpStatusCode)status);
        }
    }
    [Theory]
    [InlineData(202, true, true, OtpChannel.Email, true)]
    [InlineData(400, true, true, OtpChannel.Email, false)]
    [InlineData(503, true, true, OtpChannel.Email, false)]
    [InlineData(202, false, true, OtpChannel.Email, false)]
    [InlineData(202, true, false, OtpChannel.Email, false)]
    [InlineData(202, true, true, OtpChannel.Sms, false)]
    public async Task DeliveryIsExplicitAllowlistedAndNeverFallsBack(int status, bool configured, bool allowlisted, OtpChannel channel, bool success)
    {
        var recipient = "tester@example.invalid";
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["IndiaWorks:Otp:Provider"] = "SendGrid",
            ["IndiaWorks:Otp:ApiKey"] = configured ? "synthetic" : null,
            ["IndiaWorks:Otp:FromEmail"] = "sender@example.invalid",
            ["IndiaWorks:Otp:AllowedRecipientSha256"] = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(allowlisted ? recipient : "other@example.invalid")))
        }).Build();
        var handler = new Handler(status);
        var result = await new SendGridOtpSender(new HttpClient(handler), configuration).SendAsync(new(Guid.NewGuid(), OtpPurpose.Login, recipient, channel, "123456"));
        Assert.Equal(success, result.Success);
        Assert.Equal(configured && allowlisted && channel == OtpChannel.Email ? 1 : 0, handler.Calls);
        if (success)
        {
            using var payload = JsonDocument.Parse(handler.Payload!);
            Assert.Contains("123456", payload.RootElement.GetProperty("content")[0].GetProperty("value").GetString());
        }
    }
}
