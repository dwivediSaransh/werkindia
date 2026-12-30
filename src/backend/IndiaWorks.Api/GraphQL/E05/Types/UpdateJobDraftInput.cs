using System;
using IndiaWorks.Application.Features.E05.Implement;

namespace IndiaWorks.Api.GraphQL.E05.Types;

/// <summary>
/// Input for updating an existing job draft.
/// </summary>
public sealed record UpdateJobDraftInput
{
    public Guid JobPostingId { get; init; }
    public Guid OrganisationId { get; init; }
    public Guid CallerUserAccountId { get; init; }
    public string? Title { get; init; }
    public string? Description { get; init; }
    public string? EngagementMode { get; init; }
    public long? RoleId { get; init; }
    public long? SpecialisationId { get; init; }
    public long? WorkContextId { get; init; }
    public int? VacancyCount { get; init; }
    public string? Urgency { get; init; }
    public DateTime? ExpiresAt { get; init; }
    public IReadOnlyList<JobDraftLocationInput>? Locations { get; init; }
    public DraftJobRequirementsInput? Requirements { get; init; }
}
