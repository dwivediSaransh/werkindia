using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
/// Request for updating an existing JobPosting draft.
/// All fields are optional (patch semantics); only provided fields are changed.
/// </summary>
/// <param name="JobPostingId">The draft job posting to update.</param>
/// <param name="OrganisationId">Organisation that owns the job draft.</param>
/// <param name="CallerUserAccountId">User account updating the draft (must be an active member).</param>
/// <param name="Title">Job title (max 250 chars).</param>
/// <param name="Description">Job description.</param>
/// <param name="EngagementMode">FullTime / PartTime / Contract / etc.</param>
/// <param name="RoleId">Canonical role identifier.</param>
/// <param name="SpecialisationId">Optional specialisation within the role.</param>
/// <param name="WorkContextId">Optional work-context within the role.</param>
/// <param name="VacancyCount">Optional number of vacancies (must be positive).</param>
/// <param name="Urgency">Urgency level.</param>
/// <param name="ExpiresAt">Optional expiry date for the posting.</param>
/// <param name="Locations">Ordered location replacement. Null leaves locations alone; the first entry is primary.</param>
/// <param name="Requirements">Optional replacement groups. Omitted groups are preserved, empty lists clear their groups and Any clears experience.</param>
public sealed record UpdateJobDraftRequest(
    Guid JobPostingId,
    Guid OrganisationId,
    Guid CallerUserAccountId,
    string? Title = null,
    string? Description = null,
    EngagementMode? EngagementMode = null,
    long? RoleId = null,
    long? SpecialisationId = null,
    long? WorkContextId = null,
    int? VacancyCount = null,
    Urgency? Urgency = null,
    DateTime? ExpiresAt = null,
    IReadOnlyList<DraftJobLocationInput>? Locations = null,
    DraftJobRequirementsInput? Requirements = null);
