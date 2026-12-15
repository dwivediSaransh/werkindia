namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
/// Request to retrieve the publication history for a job posting.
/// </summary>
public sealed record GetJobPublicationHistoryRequest(
    Guid JobPostingId,
    Guid OrganisationId,
    Guid CallerUserAccountId);
