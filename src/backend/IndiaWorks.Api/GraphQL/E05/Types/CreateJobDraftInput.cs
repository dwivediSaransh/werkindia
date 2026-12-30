using System;
using IndiaWorks.Application.Features.E05.Implement;

namespace IndiaWorks.Api.GraphQL.E05.Types;

/// <summary>
/// Input for creating a new job draft.
/// </summary>
public sealed record CreateJobDraftInput
{
    public Guid OrganisationId { get; init; }
    public Guid CallerUserAccountId { get; init; }
    public string Title { get; init; } = default!;
    public string Description { get; init; } = default!;
    public string EngagementMode { get; init; } = default!;
    public long RoleId { get; init; }
    public long? SpecialisationId { get; init; }
    public long? WorkContextId { get; init; }
    public int? VacancyCount { get; init; }
    public string? Urgency { get; init; }
    public DateTime? ExpiresAt { get; init; }
    public IReadOnlyList<JobDraftLocationInput>? Locations { get; init; }
    public DraftJobRequirementsInput? Requirements { get; init; }
}
