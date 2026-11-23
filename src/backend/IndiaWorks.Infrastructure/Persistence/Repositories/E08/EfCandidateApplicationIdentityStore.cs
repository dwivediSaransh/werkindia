using IndiaWorks.Application.Features.E08.Implement;
using IndiaWorks.Domain.E06;
using Microsoft.EntityFrameworkCore;
namespace IndiaWorks.Infrastructure.Persistence.Repositories.E08;
public sealed class EfCandidateApplicationIdentityStore(AppDbContext db) : ICandidateApplicationIdentityStore
{
 public async Task<T> WithLockAsync<T>(Guid userId,Guid jobId,Func<Task<T>> action,CancellationToken ct)
 {
  return await db.Database.CreateExecutionStrategy().ExecuteAsync(async()=>{
   await using var transaction=await db.Database.BeginTransactionAsync(ct);
   // The account lock also serialises first-use profile creation across different jobs.
   var resource="candidate-application:"+userId.ToString("N");
   await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource={resource},@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=15000; IF @r<0 THROW 51000,'Application lock unavailable',1;",ct);
   // Share the publication lock so a concurrent pause/close cannot race the final open-job check.
   var organisationId=await db.JobPostings.Where(x=>x.Id==jobId).Select(x=>x.OrganisationId).FirstOrDefaultAsync(ct);
   if(organisationId!=Guid.Empty)
   {
    var jobResource="job-publication:"+organisationId.ToString("N");
    await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @r int; EXEC @r=sys.sp_getapplock @Resource={jobResource},@LockMode='Exclusive',@LockOwner='Transaction',@LockTimeout=15000; IF @r<0 THROW 51000,'Job lock unavailable',1;",ct);
   }
   var result=await action();await transaction.CommitAsync(ct);return result;
  });
 }
 public async Task<CandidateProfile> EnsureOwnAsync(Guid userId,string? name,CancellationToken ct)
 {
  var profile=await db.CandidateProfiles.SingleOrDefaultAsync(x=>x.UserAccountId==userId,ct);
  if(profile is null){profile=CandidateProfile.Create(userId,name);db.CandidateProfiles.Add(profile);}
  else if(!string.IsNullOrWhiteSpace(name)) profile.UpdateDisplayName(name);
  await db.SaveChangesAsync(ct);return profile;
 }
 public Task<bool> OwnsAsync(Guid userId,Guid candidateId,CancellationToken ct)=>db.CandidateProfiles.AnyAsync(x=>x.Id==candidateId&&x.UserAccountId==userId,ct);
 public async Task<bool> IsBlockedAsync(Guid candidateId,Guid jobId,CancellationToken ct)
 {
  var org=await db.JobPostings.Where(x=>x.Id==jobId).Select(x=>x.OrganisationId).FirstOrDefaultAsync(ct);
  return await db.CandidateOrganisationBlocks.AnyAsync(x=>x.CandidateProfileId==candidateId&&x.OrganisationId==org&&x.Status==IndiaWorks.Domain.E13.CandidateOrganisationBlockStatus.Active,ct);
 }
}
