using System;
using System.Collections.Generic;
using System.Linq;
using IndiaWorks.Domain.E07;

namespace IndiaWorks.Api.GraphQL.E07.Types;

public sealed record FacetBucket(string Key, string? Label, int Count);

public sealed class JobSearchFacetsPayload
{
    public IReadOnlyList<FacetBucket> Roles { get; init; } = Array.Empty<FacetBucket>();
    public IReadOnlyList<FacetBucket> Specialisations { get; init; } = Array.Empty<FacetBucket>();
    public IReadOnlyList<FacetBucket> Locations { get; init; } = Array.Empty<FacetBucket>();
    public IReadOnlyList<FacetBucket> WorkModes { get; init; } = Array.Empty<FacetBucket>();
    public IReadOnlyList<FacetBucket> EngagementTypes { get; init; } = Array.Empty<FacetBucket>();
    public IReadOnlyList<FacetBucket> Experience { get; init; } = Array.Empty<FacetBucket>();
    public IReadOnlyList<FacetBucket> EducationLevels { get; init; } = Array.Empty<FacetBucket>();
    public IReadOnlyList<FacetBucket> Courses { get; init; } = Array.Empty<FacetBucket>();
    public IReadOnlyList<FacetBucket> Shifts { get; init; } = Array.Empty<FacetBucket>();
    public IReadOnlyList<FacetBucket> SalaryBands { get; init; } = Array.Empty<FacetBucket>();

    public static JobSearchFacetsPayload FromDomain(JobSearchFacetCounts domain)
    {
        return new JobSearchFacetsPayload
        {
            Roles = domain.RoleIds != null ? domain.RoleIds.Select(kv => new FacetBucket(kv.Key.ToString(), null, kv.Value)).ToList() : new List<FacetBucket>(),
            Specialisations = domain.SpecialisationIds != null ? domain.SpecialisationIds.Select(kv => new FacetBucket(kv.Key.ToString(), null, kv.Value)).ToList() : new List<FacetBucket>(),
            WorkModes = domain.WorkModes != null ? domain.WorkModes.Select(kv => new FacetBucket(kv.Key.ToString(), null, kv.Value)).ToList() : new List<FacetBucket>(),
            EngagementTypes = domain.EngagementModes != null ? domain.EngagementModes.Select(kv => new FacetBucket(kv.Key.ToString(), null, kv.Value)).ToList() : new List<FacetBucket>(),
            EducationLevels = domain.EducationLevelCounts != null ? domain.EducationLevelCounts.Select(kv => new FacetBucket(kv.Key, null, kv.Value)).ToList() : new List<FacetBucket>(),
            Experience = domain.ExperienceBucketCounts != null ? domain.ExperienceBucketCounts.Select(kv => new FacetBucket(kv.Key, null, kv.Value)).ToList() : new List<FacetBucket>(),
            Courses = domain.CourseCodeCounts != null ? domain.CourseCodeCounts.Select(kv => new FacetBucket(kv.Key, null, kv.Value)).ToList() : new List<FacetBucket>()
        };
    }
}
