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

public sealed class JobPostingBatchDataLoader : BatchDataLoader<Guid, JobPostingDataLoaderPayload>
{
    private readonly IServiceScopeFactory _scopeFactory;

    public JobPostingBatchDataLoader(
        IServiceScopeFactory scopeFactory,
        IBatchScheduler batchScheduler,
        DataLoaderOptions options)
        : base(batchScheduler, options)
    {
        _scopeFactory = scopeFactory;
    }

    protected override async Task<IReadOnlyDictionary<Guid, JobPostingDataLoaderPayload>> LoadBatchAsync(
        IReadOnlyList<Guid> keys,
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var distinctKeys = keys.Distinct().ToList();
        var jobs = await db.JobPostings
            .AsNoTracking()
            .Where(j => distinctKeys.Contains(j.Id))
            .Select(j => new JobPostingDataLoaderPayload(
                j.Id,
                j.OrganisationId,
                j.Title,
                j.Description,
                j.EngagementMode.ToString(),
                j.VacancyCount,
                j.Status.ToString(),
                j.PostedAt))
            .ToDictionaryAsync(j => j.Id, cancellationToken);

        return jobs;
    }
}
