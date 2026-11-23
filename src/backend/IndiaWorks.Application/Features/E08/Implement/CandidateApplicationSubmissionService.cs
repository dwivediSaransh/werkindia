using IndiaWorks.Domain.E06;
namespace IndiaWorks.Application.Features.E08.Implement;
public interface ICandidateApplicationIdentityStore
{
 Task<T> WithLockAsync<T>(Guid userId, Guid jobId, Func<Task<T>> action, CancellationToken ct);
 Task<CandidateProfile> EnsureOwnAsync(Guid userId, string? displayName, CancellationToken ct);
 Task<bool> OwnsAsync(Guid userId, Guid candidateId, CancellationToken ct);
 Task<bool> IsBlockedAsync(Guid candidateId, Guid jobId, CancellationToken ct);
}
public sealed class CandidateApplicationSubmissionService(ICandidateApplicationIdentityStore identity, IApplyToJobService apply)
{
 public Task<ApplyToJobResult> SubmitAsync(Guid caller, Guid jobId, string? displayName, CancellationToken ct) =>
  identity.WithLockAsync(caller,jobId,async()=>{
   if(jobId==Guid.Empty || string.IsNullOrWhiteSpace(displayName) || displayName.Trim().Length>100)
    return ApplyToJobResult.Fail("VALIDATION_FAILED","Enter your name to share with this employer.");
   var profile=await identity.EnsureOwnAsync(caller,displayName.Trim(),ct);
   if(profile.ProfileStatus!=CandidateProfileStatus.Active || await identity.IsBlockedAsync(profile.Id,jobId,ct))
    return ApplyToJobResult.Fail("FORBIDDEN","This application is unavailable for the current profile.");
   return await apply.ApplyAsync(new(profile.Id,jobId),ct);
  },ct);
}
