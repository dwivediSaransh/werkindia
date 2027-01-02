using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E05;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.Infrastructure.Persistence.Repositories.E05;
using IndiaWorks.IntegrationTests.Database;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace IndiaWorks.IntegrationTests.GraphQL.E07;

public sealed class JobPublicationProjectionTests : IClassFixture<SqlServerContainerFixture>, IAsyncLifetime
{
    private readonly SqlServerContainerFixture _database;

    public JobPublicationProjectionTests(SqlServerContainerFixture database) => _database = database;

    public async Task InitializeAsync()
    {
        await using var db = JobSearchTestDatabase.CreateContext(_database);
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task LoadAsync_IncludesJobFamilyAndWorkContextNavigations()
    {
        await using var db = JobSearchTestDatabase.CreateContext(_database);

        var organisation = Organisation.Create("Publication Projection Org");
        db.Organisations.Add(organisation);
        await db.SaveChangesAsync();

        var version = TaxonomyVersion.Create("v1", DateTime.UtcNow, TaxonomyVersionStatus.Active);
        db.TaxonomyVersions.Add(version);
        await db.SaveChangesAsync();

        var family = JobFamily.Create("DELIVERY", "Delivery", version.Id);
        db.JobFamilies.Add(family);
        await db.SaveChangesAsync();

        var role = Role.Create("Delivery Driver", "delivery-driver", family.Id, version.Id);
        db.Roles.Add(role);
        await db.SaveChangesAsync();

        var context = WorkContext.Create(role.Id, "REMOTE", "Remote");
        db.WorkContexts.Add(context);
        await db.SaveChangesAsync();

        var job = JobPosting.Create(organisation.Id, "Published Delivery Driver", "Deliver parcels across the region.", EngagementMode.FullTime);
        job.Submit();
        job.Publish();

        var postingRole = JobPostingRole.Create(job.Id, role.Id, workContextId: context.Id);
        typeof(JobPostingRole).GetProperty(nameof(JobPostingRole.Role))!.SetValue(postingRole, role);
        typeof(JobPostingRole).GetProperty(nameof(JobPostingRole.WorkContext))!.SetValue(postingRole, context);
        job.JobPostingRole.Add(postingRole);
        db.JobPostings.Add(job);
        await db.SaveChangesAsync();

        var store = new EfJobPublicationStore(db);
        var loaded = await store.LoadAsync(job.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        var loadedPostingRole = Assert.Single(loaded!.JobPostingRole);
        Assert.NotNull(loadedPostingRole.Role.JobFamily);
        Assert.Equal("Delivery", loadedPostingRole.Role.JobFamily!.Name);
        Assert.NotNull(loadedPostingRole.WorkContext);
        Assert.Equal("Remote", loadedPostingRole.WorkContext!.Name);
    }
}