using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GreenDonut;
using IndiaWorks.Api.GraphQL.E15.Types;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IndiaWorks.Api.GraphQL.E15.DataLoaders;

public sealed class CandidateProfileBatchDataLoader : BatchDataLoader<Guid, CandidateProfileDataLoaderPayload>
{
    private readonly IServiceScopeFactory _scopeFactory;

    public CandidateProfileBatchDataLoader(
        IServiceScopeFactory scopeFactory,
        IBatchScheduler batchScheduler,
        DataLoaderOptions options)
        : base(batchScheduler, options)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task<IReadOnlyDictionary<Guid, CandidateProfileDataLoaderPayload>> LoadBatchAsync(
        IReadOnlyList<Guid> keys,
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var distinctKeys = keys.Distinct().ToList();
        var profiles = await db.CandidateProfiles
            .AsNoTracking()
            .Where(p => distinctKeys.Contains(p.Id))
            .Select(p => new CandidateProfileDataLoaderPayload(
                p.Id,
                p.DisplayName,
                p.ProfileStatus.ToString(),
                p.VisibilityStatus.ToString(),
                p.DiscoverabilityStatus.ToString()))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        return profiles;
    }
}
