using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Infrastructure.Notifications;
using Microsoft.Extensions.Options;
namespace IndiaWorks.Application.Tests.E09;
public sealed class EmployerApplicationEmailSenderTests
{
 private sealed class Handler(HttpStatusCode status):HttpMessageHandler
 {
  public string? Payload; public int Calls;
  protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
  {Calls++;Assert.Equal("https://api.sendgrid.com/v3/mail/send",request.RequestUri!.ToString());Payload=await request.Content!.ReadAsStringAsync(ct);var response=new HttpResponseMessage(status);response.Headers.Add("X-Message-Id","provider-test-id");return response;}
 }
 [Theory]
 [InlineData(202,true,false)] [InlineData(400,false,false)] [InlineData(429,false,true)] [InlineData(503,false,true)]
 public async Task ProviderOutcomeIsRecordedWithoutPretendingAcceptanceMeansDelivered(int status,bool accepted,bool retry)
 {
  var recipient="tester@example.invalid";var handler=new Handler((HttpStatusCode)status);
  var options=new EmployerEmailOptions{Enabled=true,ApiKey="synthetic-test-key",FromEmail="sender@example.invalid",PublicBaseUrl="https://example.invalid",AllowedRecipientSha256=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(recipient)))};
  var work=new EmployerEmailWork(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),recipient,"Driver role");
  var result=await new SendGridEmployerApplicationEmailSender(new HttpClient(handler),Options.Create(options)).SendAsync(work,default);
  Assert.Equal(accepted,result.Accepted);Assert.Equal(retry,result.Retryable);Assert.Equal(1,handler.Calls);
  using var json=JsonDocument.Parse(handler.Payload!);Assert.Equal("New application: Driver role",json.RootElement.GetProperty("subject").GetString());
  Assert.Equal(work.NotificationId.ToString("N"),json.RootElement.GetProperty("custom_args").GetProperty("indiaworks_notification_id").GetString());
  Assert.DoesNotContain(recipient,json.RootElement.GetProperty("content")[0].GetProperty("value").GetString());
 }
 [Theory] [InlineData("")] [InlineData("invalid")]
 public async Task MissingOrMalformedAllowlistFailsClosed(string allowlist)
 {
  var handler=new Handler(HttpStatusCode.Accepted);
  var options=new EmployerEmailOptions{Enabled=true,ApiKey="synthetic-test-key",FromEmail="sender@example.invalid",PublicBaseUrl="https://example.invalid",AllowedRecipientSha256=allowlist};
  var result=await new SendGridEmployerApplicationEmailSender(new HttpClient(handler),Options.Create(options)).SendAsync(new(Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),Guid.NewGuid(),"tester@example.invalid","Driver"),default);
  Assert.False(result.Accepted);Assert.Equal("RECIPIENT_NOT_ALLOWLISTED",result.ErrorCode);Assert.Equal(0,handler.Calls);
 }
}
