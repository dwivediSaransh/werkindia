namespace IndiaWorks.Application.Features.E09.Implement;
public sealed record EmployerEmailWork(Guid NotificationId, Guid ApplicationId, Guid OrganisationId, Guid? RecipientAccountId, string? RecipientAddress, string JobTitle);
public sealed record EmployerEmailSendResult(bool Accepted, string? ProviderMessageId=null, string? ErrorCode=null, bool Retryable=false);
public interface IEmployerApplicationEmailSender { Task<EmployerEmailSendResult> SendAsync(EmployerEmailWork work,CancellationToken ct); }
public interface IEmployerApplicationNotificationQueue
{
 Task<EmployerEmailWork?> ClaimAsync(CancellationToken ct);
 Task CompleteAsync(Guid id,EmployerEmailSendResult result,CancellationToken ct);
}
public sealed class EmployerApplicationEmailDispatcher(IEmployerApplicationNotificationQueue queue,IEmployerApplicationEmailSender sender)
{
 public async Task<bool> DispatchOneAsync(CancellationToken ct)
 {
  var work=await queue.ClaimAsync(ct);if(work is null)return false;
  var result=string.IsNullOrWhiteSpace(work.RecipientAddress)
   ? new EmployerEmailSendResult(false,ErrorCode:"VERIFIED_RECIPIENT_UNAVAILABLE") : await sender.SendAsync(work,ct);
  await queue.CompleteAsync(work.NotificationId,result,ct);return true;
 }
}
