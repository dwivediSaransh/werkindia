using System;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Api.GraphQL.E07.Types;

/// <summary>
/// Input type for job search.
/// </summary>
public sealed record JobSearchInputType
{
    public string? Query { get; init; }
    public IReadOnlyList<Guid>? JobFamilyIds { get; init; }
    public IReadOnlyList<Guid>? WorkContextIds { get; init; }
    public IReadOnlyList<Guid>? RoleIds { get; init; }
    public IReadOnlyList<Guid>? SpecialisationIds { get; init; }
    public IReadOnlyList<string>? OrganisationIndustryCodes { get; init; }
    public IReadOnlyList<string>? EmployerSectors { get; init; }
    public IReadOnlyList<string>? EducationLevelCodes { get; init; }
    public IReadOnlyList<string>? EducationCourseCodes { get; init; }
    public ExperienceFilterInputType? Experience { get; init; }
    public IReadOnlyList<EngagementMode>? EngagementTypes { get; init; }
    public IReadOnlyList<WorkMode>? WorkModes { get; init; }
    public IReadOnlyList<Urgency>? HiringUrgency { get; init; }
    public IReadOnlyList<string>? WorkplaceTags { get; init; }
    public JobLocationFilterInputType? Location { get; init; }
    public SalaryFilterInputType? Salary { get; init; }
    public IReadOnlyList<string>? ShiftTypes { get; init; }
    public SearchDatePosted? PostedWithin { get; init; }
    public IReadOnlyList<string>? EmployeeBands { get; init; }
    public bool? VerifiedEmployerOnly { get; init; }
    public bool? DirectEmployerOnly { get; init; }
    public IReadOnlyList<string>? SourceTypes { get; init; }
    public bool? HasImmediateCall { get; init; }
    public bool? HasWhatsAppContact { get; init; }
    public bool? FresherFriendly { get; init; }
    public IReadOnlyList<Guid>? SkillIds { get; init; }
    public IReadOnlyList<Guid>? LanguageIds { get; init; }
    public IReadOnlyList<string>? LanguageCodes { get; init; }
    public IReadOnlyList<Guid>? CredentialTypeIds { get; init; }
    public IReadOnlyList<Guid>? AssetTypeIds { get; init; }
    public IReadOnlyList<Guid>? BenefitTypeIds { get; init; }
    public IReadOnlyList<string>? BenefitCodes { get; init; }
    public JobSort Sort { get; init; } = JobSort.Relevance;
    public int? First { get; init; }
    public string? After { get; init; }
}