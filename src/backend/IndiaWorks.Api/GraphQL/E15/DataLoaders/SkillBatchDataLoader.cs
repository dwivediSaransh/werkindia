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

public sealed class SkillBatchDataLoader : BatchDataLoader<long, SkillDataLoaderPayload>
{
    private readonly IServiceScopeFactory _scopeFactory;

    public SkillBatchDataLoader(
        IServiceScopeFactory scopeFactory,
        IBatchScheduler batchScheduler,
        DataLoaderOptions options)
        : base(batchScheduler, options)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task<IReadOnlyDictionary<long, SkillDataLoaderPayload>> LoadBatchAsync(
        IReadOnlyList<long> keys,
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var distinctKeys = keys.Distinct().ToList();
        var skills = await db.Skills
            .AsNoTracking()
            .Where(s => distinctKeys.Contains(s.Id))
            .Select(s => new SkillDataLoaderPayload(
                s.Id,
                s.Code,
                s.Name,
                s.IsActive))
            .ToDictionaryAsync(s => s.Id, cancellationToken);

        return skills;
    }
}
