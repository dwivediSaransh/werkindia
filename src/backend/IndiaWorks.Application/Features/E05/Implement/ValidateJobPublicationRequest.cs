using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
/// Request for validating a job posting before publication.
/// </summary>
/// <param name="JobPostingId">The job posting to validate.</param>
/// <param name="OrganisationId">Organisation that owns the job posting.</param>
/// <param name="CallerUserAccountId">User account performing the validation (must be an active member).</param>
public sealed record ValidateJobPublicationRequest(
    Guid JobPostingId,
    Guid OrganisationId,
    Guid CallerUserAccountId);