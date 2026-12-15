using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Api.GraphQL.E15.DataLoaders;
using IndiaWorks.Api.GraphQL.E15.Types;

namespace IndiaWorks.Api.GraphQL.E15;

[ExtendObjectType(OperationTypeNames.Query)]
public sealed class ExposeQueries
{
    public async Task<IReadOnlyList<OrganisationDataLoaderPayload>> BatchOrganisations(
        IReadOnlyList<Guid> ids,
        OrganisationBatchDataLoader dataLoader,
        CancellationToken ct = default)
    {
        if (ids == null || ids.Count == 0)
        {
            return Array.Empty<OrganisationDataLoaderPayload>();
        }

        var results = await dataLoader.LoadAsync(ids.ToArray(), ct);
        return results.Where(r => r != null).ToList()!;
    }

    public async Task<IReadOnlyList<JobPostingDataLoaderPayload>> BatchJobPostings(
        IReadOnlyList<Guid> ids,
        JobPostingBatchDataLoader dataLoader,
        CancellationToken ct = default)
    {
        if (ids == null || ids.Count == 0)
        {
            return Array.Empty<JobPostingDataLoaderPayload>();
        }

        var results = await dataLoader.LoadAsync(ids.ToArray(), ct);
        return results.Where(r => r != null).ToList()!;
    }

    public async Task<IReadOnlyList<CandidateProfileDataLoaderPayload>> BatchCandidateProfiles(
        IReadOnlyList<Guid> ids,
        CandidateProfileBatchDataLoader dataLoader,
        CancellationToken ct = default)
    {
        if (ids == null || ids.Count == 0)
        {
            return Array.Empty<CandidateProfileDataLoaderPayload>();
        }

        var results = await dataLoader.LoadAsync(ids.ToArray(), ct);
        return results.Where(r => r != null).ToList()!;
    }

    public async Task<IReadOnlyList<RoleDataLoaderPayload>> BatchRoles(
        IReadOnlyList<long> ids,
        RoleBatchDataLoader dataLoader,
        CancellationToken ct = default)
    {
        if (ids == null || ids.Count == 0)
        {
            return Array.Empty<RoleDataLoaderPayload>();
        }

        var results = await dataLoader.LoadAsync(ids.ToArray(), ct);
        return results.Where(r => r != null).ToList()!;
    }

    public async Task<IReadOnlyList<SkillDataLoaderPayload>> BatchSkills(
        IReadOnlyList<long> ids,
        SkillBatchDataLoader dataLoader,
        CancellationToken ct = default)
    {
        if (ids == null || ids.Count == 0)
        {
            return Array.Empty<SkillDataLoaderPayload>();
        }

        var results = await dataLoader.LoadAsync(ids.ToArray(), ct);
        return results.Where(r => r != null).ToList()!;
    }

    public async Task<IReadOnlyList<GeographyDataLoaderPayload>> BatchGeographies(
        IReadOnlyList<Guid> ids,
        GeographyBatchDataLoader dataLoader,
        CancellationToken ct = default)
    {
        if (ids == null || ids.Count == 0)
        {
            return Array.Empty<GeographyDataLoaderPayload>();
        }

        var results = await dataLoader.LoadAsync(ids.ToArray(), ct);
        return results.Where(r => r != null).ToList()!;
    }
}
