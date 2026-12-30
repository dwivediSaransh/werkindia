using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
/// Request for creating a new JobPosting draft.
/// </summary>
/// <param name="OrganisationId">Organisation that owns the job draft.</param>
/// <param name="CallerUserAccountId">User account creating the draft (must be an active member).</param>
/// <param name="Title">Job title (max 250 chars).</param>
/// <param name="Description">Job description.</param>
/// <param name="EngagementMode">FullTime / PartTime / Contract / etc.</param>
/// <param name="RoleId">Canonical role identifier.</param>
/// <param name="SpecialisationId">Optional specialisation within the role.</param>
/// <param name="WorkContextId">Optional work-context within the role.</param>
/// <param name="VacancyCount">Optional number of vacancies (must be positive).</param>
/// <param name="Urgency">Urgency level (default Normal).</param>
/// <param name="ExpiresAt">Optional expiry date for the posting.</param>
/// <param name="Locations">Optional ordered locations. The first entry is primary.</param>
/// <param name="Requirements">Optional structured requirements explicitly chosen by the employer.</param>
public sealed record CreateJobDraftRequest(
    Guid OrganisationId,
    Guid CallerUserAccountId,
    string Title,
    string Description,
    EngagementMode EngagementMode,
    long RoleId,
    long? SpecialisationId = null,
    long? WorkContextId = null,
    int? VacancyCount = null,
    Urgency Urgency = Urgency.Normal,
    DateTime? ExpiresAt = null,
    IReadOnlyList<DraftJobLocationInput>? Locations = null,
    DraftJobRequirementsInput? Requirements = null);
