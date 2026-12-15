using System;
using System.Collections.Generic;

namespace IndiaWorks.Api.GraphQL.E07.Types;

public sealed class JobDetailView
{
    public Guid Id { get; init; }
    public Guid JobPostingId { get; init; }
    public string Description { get; init; } = "";
    public string? RoleName { get; init; }
    public string? PayFrequency { get; init; }
    public string? MinEducationLevelCode { get; init; }
    public string? CourseCode { get; init; }
    public int? VacancyCount { get; init; }
    public DateTime? PostedAt { get; init; }
    public DateTime? ExpiresAt { get; init; }
    public bool HasBonus { get; init; }
    public bool HasIncentive { get; init; }
    public string Title { get; init; } = default!;
    public string OrganisationName { get; init; } = default!;
    public string? DescriptionSnippet { get; init; }
    public string? WorkContext { get; init; }
    public string WorkMode { get; init; } = "ONSITE";
    public string EngagementMode { get; init; } = "FULL_TIME";
    public string? ShiftType { get; init; }
    public int? MinExperienceMonths { get; init; }
    public int? MaxExperienceMonths { get; init; }
    public bool FresherFriendly { get; init; }
    public decimal? MinSalary { get; init; }
    public decimal? MaxSalary { get; init; }
    public string Currency { get; init; } = "INR";
    public string? PrimaryCity { get; init; }
    public string? PrimaryState { get; init; }
    public string Urgency { get; init; } = "STANDARD";
    public bool HasImmediateCall { get; init; }
    public bool HasWhatsAppContact { get; init; }
    public CandidateJobMatch? Match { get; init; }
    public bool IsSaved { get; init; }
    public IReadOnlyList<string> AvailableActions { get; init; } = Array.Empty<string>();
    public string PublicShareUrl { get; init; } = default!;
}
