using IndiaWorks.Application.Features.E09.Implement;
using IndiaWorks.Domain.E02;
using Microsoft.EntityFrameworkCore;
namespace IndiaWorks.Infrastructure.Persistence.Repositories.E09;
public sealed class EfEmployerApplicationNotificationQueue(AppDbContext db) : IEmployerApplicationNotificationQueue
{
 public async Task<EmployerEmailWork?> ClaimAsync(CancellationToken ct)
 {
  await using var tx=await db.Database.BeginTransactionAsync(ct);
  var now=DateTime.UtcNow;
  await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE [EmployerApplicationNotifications] SET [Status]='Failed',[ErrorCode]='DELIVERY_LEASE_EXHAUSTED',[LeaseUntil]=NULL WHERE [Status]='Processing' AND [Attempts]>=5 AND [LeaseUntil]<{now}",ct);
  var notice=await db.EmployerApplicationNotifications.FromSqlInterpolated($"SELECT TOP (1) * FROM [EmployerApplicationNotifications] WITH (UPDLOCK,READPAST,ROWLOCK) WHERE (([Status] IN ('Queued','Retry') AND [NextAttemptAt]<={now}) OR ([Status]='Processing' AND [LeaseUntil]<{now})) AND [Attempts]<5 ORDER BY [CreatedAt],[Id]").FirstOrDefaultAsync(ct);
  if(notice is null){await tx.CommitAsync(ct);return null;}
  notice.Claim(now);await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
  var member=await db.OrganisationMemberships.SingleOrDefaultAsync(x=>x.OrganisationId==notice.OrganisationId&&x.UserAccountId==notice.RecipientAccountId,ct);
  string? recipient=null;
  if(member is {Status:MembershipStatus.Active} && member.CanManageJobs())
   recipient=await db.LoginIdentifiers.Where(x=>x.AccountId==notice.RecipientAccountId&&x.VerifiedOn!=null&&x.Identifier.Contains("@")).OrderBy(x=>x.CreatedOn).Select(x=>x.Identifier).FirstOrDefaultAsync(ct);
  var title=await db.JobPostings.Where(x=>x.Id==notice.JobPostingId).Select(x=>x.Title).SingleAsync(ct);
  return new(notice.Id,notice.ApplicationId,notice.OrganisationId,notice.RecipientAccountId,recipient,title);
 }
 public async Task CompleteAsync(Guid id,EmployerEmailSendResult result,CancellationToken ct)
 {
  var notice=await db.EmployerApplicationNotifications.SingleAsync(x=>x.Id==id,ct);
  if(result.Accepted)notice.Accept(result.ProviderMessageId,DateTime.UtcNow);
  else notice.Fail(result.ErrorCode??"PROVIDER_FAILURE",result.Retryable,DateTime.UtcNow);
  await db.SaveChangesAsync(ct);
 }
}
