namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
/// Request to perform a job lifecycle action (publish, pause, resume, close).
/// </summary>
public sealed record JobLifecycleRequest(
    Guid JobPostingId,
    Guid OrganisationId,
    Guid CallerUserAccountId);
