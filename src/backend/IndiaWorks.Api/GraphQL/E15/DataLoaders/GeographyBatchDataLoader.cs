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

public sealed class GeographyBatchDataLoader : BatchDataLoader<Guid, GeographyDataLoaderPayload>
{
    private readonly IServiceScopeFactory _scopeFactory;

    public GeographyBatchDataLoader(
        IServiceScopeFactory scopeFactory,
        IBatchScheduler batchScheduler,
        DataLoaderOptions options)
        : base(batchScheduler, options)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task<IReadOnlyDictionary<Guid, GeographyDataLoaderPayload>> LoadBatchAsync(
        IReadOnlyList<Guid> keys,
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var distinctKeys = keys.Distinct().ToList();
        var geos = await db.Geographies
            .AsNoTracking()
            .Where(g => distinctKeys.Contains(g.Id))
            .Select(g => new GeographyDataLoaderPayload(
                g.Id,
                g.Type.ToString(),
                g.Code,
                g.Name))
            .ToDictionaryAsync(g => g.Id, cancellationToken);

        return geos;
    }
}
