using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Domain.E07;

namespace IndiaWorks.Api.GraphQL.E07.Types;

public sealed record FacetBucket(string Key, string? Label, int Count, bool Selected = false);

public sealed class JobSearchFacetsPayload
{
    public IReadOnlyList<FacetBucket> Roles { get; init; } = [];
    public IReadOnlyList<FacetBucket> Specialisations { get; init; } = [];
    public IReadOnlyList<FacetBucket> JobFamilies { get; init; } = [];
    public IReadOnlyList<FacetBucket> WorkContexts { get; init; } = [];
    public IReadOnlyList<FacetBucket> Locations { get; init; } = [];
    public IReadOnlyList<FacetBucket> WorkModes { get; init; } = [];
    public IReadOnlyList<FacetBucket> EngagementTypes { get; init; } = [];
    public IReadOnlyList<FacetBucket> Experience { get; init; } = [];
    public IReadOnlyList<FacetBucket> EducationLevels { get; init; } = [];
    public IReadOnlyList<FacetBucket> Courses { get; init; } = [];
    public IReadOnlyList<FacetBucket> Shifts { get; init; } = [];
    public IReadOnlyList<FacetBucket> SalaryBands { get; init; } = [];
    public IReadOnlyList<FacetBucket> EmployerSectors { get; init; } = [];
    public IReadOnlyList<FacetBucket> Industries { get; init; } = [];
    public IReadOnlyList<FacetBucket> Languages { get; init; } = [];
    public IReadOnlyList<FacetBucket> Benefits { get; init; } = [];

    public static JobSearchFacetsPayload FromDomain(JobSearchFacetCounts domain, JobSearchCriteria criteria) => new()
    {
        Roles = Buckets(domain.RoleIds, criteria.RoleIds),
        Specialisations = Buckets(domain.SpecialisationIds, criteria.SpecialisationIds),
        JobFamilies = Buckets(domain.JobFamilyIds, criteria.JobFamilyIds),
        WorkContexts = Buckets(domain.WorkContextIds, criteria.WorkContextIds),
        Locations = Buckets(domain.LocationIds, criteria.GeographyIds),
        WorkModes = Buckets(domain.WorkModes, criteria.WorkModes),
        EngagementTypes = Buckets(domain.EngagementModes, criteria.EngagementModes),
        EducationLevels = Buckets(domain.EducationLevelCounts, criteria.EducationLevelCodes),
        Experience = Buckets(domain.ExperienceBucketCounts),
        Courses = Buckets(domain.CourseCodeCounts, criteria.CourseCodes),
        Shifts = Buckets(domain.ShiftTypes, criteria.ShiftTypes),
        EmployerSectors = Buckets(domain.EmployerSectors, criteria.EmployerSectors),
        Industries = Buckets(domain.Industries, criteria.OrganisationIndustryCodes),
        Languages = Buckets(domain.Languages, criteria.LanguageCodes),
        Benefits = Buckets(domain.Benefits, criteria.BenefitCodes)
    };

    private static IReadOnlyList<FacetBucket> Buckets<TKey>(IReadOnlyDictionary<TKey, int> counts,
        IReadOnlyCollection<TKey>? selected = null) where TKey : notnull => counts.Select(entry =>
    {
        var key = entry.Key.ToString()!;
        return new FacetBucket(key, key, entry.Value, selected?.Contains(entry.Key) == true);
    }).OrderByDescending(bucket => bucket.Count).ThenBy(bucket => bucket.Key, StringComparer.Ordinal).ToArray();
}
