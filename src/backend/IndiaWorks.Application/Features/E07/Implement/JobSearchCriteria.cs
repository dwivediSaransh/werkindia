using System;
using System.Collections.Generic;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;

namespace IndiaWorks.Application.Features.E07.Implement;

/// <summary>
/// Normalized internal search criteria representing validated client filters,
/// sort directives, and cursor boundaries.
/// </summary>
public sealed record JobSearchCriteria(
    string? Query,
    IReadOnlyList<Guid>? JobFamilyIds,
    IReadOnlyList<Guid>? RoleIds,
    IReadOnlyList<Guid>? SpecialisationIds,
    IReadOnlyList<string>? OrganisationIndustryCodes,
    IReadOnlyList<string>? EmployerSectors,
    IReadOnlyList<string>? EducationLevelCodes,
    int? MinExperienceMonths,
    int? MaxExperienceMonths,
    IReadOnlyList<EngagementMode>? EngagementModes,
    IReadOnlyList<WorkMode>? WorkModes,
    IReadOnlyList<Urgency>? HiringUrgencies,
    IReadOnlyList<Guid>? GeographyIds,
    decimal? Latitude,
    decimal? Longitude,
    decimal? RadiusKm,
    decimal? MonthlyMinSalary,
    decimal? MonthlyMaxSalary,
    DateTime? PostedAfterUtc,
    IReadOnlyList<string>? EmployeeBands,
    bool VerifiedEmployerOnly,
    bool DirectEmployerOnly,
    bool? FresherFriendly,
    bool? HasImmediateCall,
    bool? HasWhatsAppContact,
    IReadOnlyList<Guid>? SkillIds,
    IReadOnlyList<Guid>? LanguageIds,
    IReadOnlyList<string>? LanguageCodes,
    IReadOnlyList<Guid>? CredentialTypeIds,
    IReadOnlyList<Guid>? AssetTypeIds,
    IReadOnlyList<Guid>? BenefitTypeIds,
    IReadOnlyList<string>? BenefitCodes,
    IReadOnlyList<string>? SourceTypes,
    IReadOnlyList<string>? ShiftTypes,
    JobSort Sort,
    JobSearchCursor? Cursor,
    int PageSize,
    IReadOnlyList<Guid>? WorkContextIds = null
)
{
    public IReadOnlyList<string>? CourseCodes { get; init; }
    public IReadOnlyList<PayFrequency>? PayFrequencies { get; init; }
    public bool? IncludeIncentive { get; init; }
    public bool? BonusOffered { get; init; }

    public JobSearchFilter ToDomainFilter() => new(
        Query: Query,
        JobFamilyIds: JobFamilyIds,
        WorkContextIds: WorkContextIds,
        RoleIds: RoleIds,
        SpecialisationIds: SpecialisationIds,
        WorkModes: WorkModes,
        EngagementModes: EngagementModes,
        MinMonthlySalary: MonthlyMinSalary,
        MaxMonthlySalary: MonthlyMaxSalary,
        MaxExperienceMonths: MaxExperienceMonths,
        FresherFriendly: FresherFriendly,
        VerifiedEmployerOnly: VerifiedEmployerOnly ? true : null,
        DirectEmployerOnly: DirectEmployerOnly ? true : null,
        GeographyIds: GeographyIds,
        Urgencies: HiringUrgencies,
        ShiftTypes: ShiftTypes,
        HasImmediateCall: HasImmediateCall,
        HasWhatsAppContact: HasWhatsAppContact,
        PostedAfterUtc: PostedAfterUtc,
        SkillIds: SkillIds,
        LanguageCodes: LanguageCodes,
        CredentialTypeIds: CredentialTypeIds,
        AssetTypeIds: AssetTypeIds,
        BenefitCodes: BenefitCodes,
        OrganisationIndustryCodes: OrganisationIndustryCodes,
        EmployerSectors: EmployerSectors,
        EmployeeBands: EmployeeBands,
        SourceTypes: SourceTypes,
        Latitude: Latitude,
        Longitude: Longitude,
        RadiusKm: RadiusKm
    );

    public JobSearchSort ToDomainSort() => Sort switch
    {
        JobSort.SalaryHighToLow => JobSearchSort.Salary,
        JobSort.Distance => JobSearchSort.Nearest,
        JobSort.Newest => JobSearchSort.Newest,
        JobSort.Nearest => JobSearchSort.Nearest,
        _ => JobSearchSort.Relevance
    };
}
