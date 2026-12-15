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

public sealed class RoleBatchDataLoader : BatchDataLoader<long, RoleDataLoaderPayload>
{
    private readonly IServiceScopeFactory _scopeFactory;

    public RoleBatchDataLoader(
        IServiceScopeFactory scopeFactory,
        IBatchScheduler batchScheduler,
        DataLoaderOptions options)
        : base(batchScheduler, options)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task<IReadOnlyDictionary<long, RoleDataLoaderPayload>> LoadBatchAsync(
        IReadOnlyList<long> keys,
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var distinctKeys = keys.Distinct().ToList();
        var roles = await db.Roles
            .AsNoTracking()
            .Where(r => distinctKeys.Contains(r.Id))
            .Select(r => new RoleDataLoaderPayload(
                r.Id,
                r.CanonicalName,
                r.Slug,
                r.JobFamilyId,
                r.IsActive))
            .ToDictionaryAsync(r => r.Id, cancellationToken);

        return roles;
    }
}
