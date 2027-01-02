using System;
using System.Collections.Generic;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Application.Features.E07.Implement;

public enum JobSort
{
    Relevance,
    Newest,
    SalaryHighToLow,
    Distance,
    Nearest
}

public enum SearchDatePosted
{
    Any,
    Last24Hours,
    Last3Days,
    Last7Days,
    Last30Days
}

public sealed record JobLocationFilterInput(
    IReadOnlyList<Guid>? GeographyIds = null,
    decimal? Latitude = null,
    decimal? Longitude = null,
    decimal? RadiusKm = null
);

public sealed record SalaryFilterInput(
    decimal? MonthlyMin = null,
    decimal? MonthlyMax = null,
    decimal? MinimumMonthlyEquivalent = null,
    bool? IncludeIncentive = null,
    bool? BonusOffered = null,
    IReadOnlyList<string>? PayFrequencies = null
);

public sealed record ExperienceFilterInput(
    int? MinMonths = null,
    int? MaxMonths = null,
    string? Bucket = null
);

public sealed record JobSearchInput(
    string? Query = null,
    IReadOnlyList<Guid>? JobFamilyIds = null,
    IReadOnlyList<Guid>? WorkContextIds = null,
    IReadOnlyList<Guid>? RoleIds = null,
    IReadOnlyList<Guid>? SpecialisationIds = null,
    IReadOnlyList<string>? OrganisationIndustryCodes = null,
    IReadOnlyList<string>? EmployerSectors = null,
    IReadOnlyList<string>? EducationLevelCodes = null,
    IReadOnlyList<string>? EducationCourseCodes = null,
    ExperienceFilterInput? Experience = null,
    IReadOnlyList<EngagementMode>? EngagementTypes = null,
    IReadOnlyList<WorkMode>? WorkModes = null,
    IReadOnlyList<Urgency>? HiringUrgency = null,
    IReadOnlyList<string>? WorkplaceTags = null,
    JobLocationFilterInput? Location = null,
    SalaryFilterInput? Salary = null,
    IReadOnlyList<string>? ShiftTypes = null,
    SearchDatePosted? PostedWithin = null,
    IReadOnlyList<string>? EmployeeBands = null,
    bool? VerifiedEmployerOnly = null,
    bool? DirectEmployerOnly = null,
    IReadOnlyList<string>? SourceTypes = null,
    bool? HasImmediateCall = null,
    bool? HasWhatsAppContact = null,
    bool? FresherFriendly = null,
    IReadOnlyList<Guid>? SkillIds = null,
    IReadOnlyList<Guid>? LanguageIds = null,
    IReadOnlyList<string>? LanguageCodes = null,
    IReadOnlyList<Guid>? CredentialTypeIds = null,
    IReadOnlyList<Guid>? AssetTypeIds = null,
    IReadOnlyList<Guid>? BenefitTypeIds = null,
    IReadOnlyList<string>? BenefitCodes = null,
    JobSort Sort = JobSort.Relevance,
    int? First = null,
    string? After = null
);
