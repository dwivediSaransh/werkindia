namespace IndiaWorks.Application.Features.E06.Implement;

/// <summary>
/// Request to read the authenticated caller's own candidate profile.
/// </summary>
/// <param name="CallerUserAccountId">
/// Authenticated user account id of the caller. Ownership of the returned profile is
/// always proven against this value on the server; the caller can never read another
/// candidate's profile.
/// </param>
/// <param name="CandidateProfileId">
/// Optional explicit candidate profile id. When omitted the caller's own profile is
/// resolved from <paramref name="CallerUserAccountId"/>. When supplied it must resolve
/// to a profile owned by the caller.
/// </param>
/// <param name="CorrelationId">Optional caller-supplied correlation id for tracing.</param>
public sealed record GetMyCandidateProfileRequest(
    Guid CallerUserAccountId,
    Guid? CandidateProfileId = null,
    string? CorrelationId = null);
