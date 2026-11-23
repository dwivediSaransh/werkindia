using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using IndiaWorks.Application.Features.E09.Implement;
using Microsoft.Extensions.Options;
namespace IndiaWorks.Infrastructure.Notifications;
public sealed class EmployerEmailOptions
{
 public bool Enabled{get;set;}
 public string ApiKey{get;set;}="";
 public string FromEmail{get;set;}="";
 public string FromName{get;set;}="IndiaWorks";
 public string PublicBaseUrl{get;set;}="";
 public string AllowedRecipientSha256{get;set;}="";
 public bool RestrictRecipients{get;set;}=true;
}
/// <summary>SendGrid adapter following the VisionScan transport pattern, with explicit IndiaWorks configuration.</summary>
public sealed class SendGridEmployerApplicationEmailSender(HttpClient http,IOptions<EmployerEmailOptions> options) : IEmployerApplicationEmailSender
{
 public async Task<EmployerEmailSendResult> SendAsync(EmployerEmailWork work,CancellationToken ct)
 {
  var o=options.Value;
  if(!o.Enabled || string.IsNullOrWhiteSpace(o.ApiKey)||string.IsNullOrWhiteSpace(o.FromEmail))return new(false,ErrorCode:"EMAIL_NOT_CONFIGURED");
  var recipient=work.RecipientAddress?.Trim().ToLowerInvariant();
  if(string.IsNullOrWhiteSpace(recipient))return new(false,ErrorCode:"VERIFIED_RECIPIENT_UNAVAILABLE");
  var hash=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(recipient)));
  var allowed=o.AllowedRecipientSha256.Split(',',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries);
  if(o.RestrictRecipients && (allowed.Length is 0 or >16 || allowed.Any(x=>x.Length!=64||!x.All(Uri.IsHexDigit)) || !allowed.Contains(hash,StringComparer.OrdinalIgnoreCase)))
   return new(false,ErrorCode:"RECIPIENT_NOT_ALLOWLISTED");
  var title=new string(work.JobTitle.Where(x=>!char.IsControl(x)).Take(160).ToArray());
  var subject="New application: "+title;
  var url=o.PublicBaseUrl.TrimEnd('/')+"/employer/jobs";
  var payload=new{personalizations=new[]{new{to=new[]{new{email=recipient}}}},from=new{email=o.FromEmail,name=o.FromName},subject,
   content=new[]{new{type="text/plain",value=$"A candidate has applied to your job: {title}.\n\nSign in to your IndiaWorks employer workspace to review hiring activity:\n{url}\n\nApplication reference: {work.ApplicationId:N}\n\nThis notification contains no candidate contact details."}},
   custom_args=new{indiaworks_notification_id=work.NotificationId.ToString("N")}};
  using var request=new HttpRequestMessage(HttpMethod.Post,"https://api.sendgrid.com/v3/mail/send");
  request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",o.ApiKey);request.Content=JsonContent.Create(payload);
  try{
   using var response=await http.SendAsync(request,ct);
   if(response.StatusCode==HttpStatusCode.Accepted){var id=response.Headers.TryGetValues("X-Message-Id",out var values)?values.FirstOrDefault():null;return new(true,id is {Length:<=150}?id:null);}
   return new(false,ErrorCode:"EMAIL_HTTP_"+(int)response.StatusCode,Retryable:response.StatusCode==HttpStatusCode.TooManyRequests||(int)response.StatusCode>=500);
  }catch(HttpRequestException exception){return new(false,ErrorCode:"EMAIL_NETWORK_"+exception.HttpRequestError.ToString().ToUpperInvariant(),Retryable:true);}
  catch(TaskCanceledException) when(!ct.IsCancellationRequested){return new(false,ErrorCode:"EMAIL_TIMEOUT",Retryable:true);}
 }
}
