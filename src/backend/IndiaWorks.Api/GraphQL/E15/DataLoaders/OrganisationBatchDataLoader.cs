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

public sealed class OrganisationBatchDataLoader : BatchDataLoader<Guid, OrganisationDataLoaderPayload>
{
    private readonly IServiceScopeFactory _scopeFactory;

    public OrganisationBatchDataLoader(
        IServiceScopeFactory scopeFactory,
        IBatchScheduler batchScheduler,
        DataLoaderOptions options)
        : base(batchScheduler, options)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task<IReadOnlyDictionary<Guid, OrganisationDataLoaderPayload>> LoadBatchAsync(
        IReadOnlyList<Guid> keys,
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var distinctKeys = keys.Distinct().ToList();
        var organisations = await db.Organisations
            .AsNoTracking()
            .Where(o => distinctKeys.Contains(o.Id))
            .Select(o => new OrganisationDataLoaderPayload(
                o.Id,
                o.LegalName,
                o.TradeName,
                o.Sector.HasValue ? o.Sector.Value.ToString() : null,
                o.VerificationStatus.ToString()))
            .ToDictionaryAsync(o => o.Id, cancellationToken);

        return organisations;
    }
}
