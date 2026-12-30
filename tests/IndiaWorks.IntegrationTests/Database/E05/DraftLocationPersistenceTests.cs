using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E05;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.Infrastructure.Persistence.Repositories.E02;
using IndiaWorks.Infrastructure.Persistence.Repositories.E03;
using IndiaWorks.Infrastructure.Persistence.Repositories.E05;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace IndiaWorks.IntegrationTests.Database.E05;

public sealed class DraftLocationPersistenceTests(SqlServerContainerFixture database)
    : IClassFixture<SqlServerContainerFixture>
{
    [Fact]
    public async Task LocationPatches_AreAppliedAtomicallyAndCanBeRetried()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(database.ConnectionString)
            .Options;
        var employer = UserAccount.Create("Employer");
        var organisation = Organisation.Create("Test employer");
        var membership = OrganisationMembership.Create(organisation.Id, employer.Id, OrganisationRole.Owner);
        var job = JobPosting.Create(organisation.Id, "Driver", "Local route", EngagementMode.FullTime);
        var city = Geography.Create(GeographyType.City, "Test city");
        var locality = Geography.Create(GeographyType.Locality, "Test locality", parentId: city.Id);
        var postalCode = Geography.Create(GeographyType.Pin, "Test postal area", parentId: locality.Id);
        var original = JobLocation.Create(job.Id, geographyId: city.Id, addressLine1: "Dispatch office", isPrimary: true);

        await using (var seed = new AppDbContext(options))
        {
            await seed.Database.MigrateAsync();
            seed.AddRange(employer, organisation, membership, job, city, locality, postalCode, original);
            await seed.SaveChangesAsync();
        }

        var firstPatch = new UpdateJobDraftRequest(job.Id, organisation.Id, employer.Id,
            Locations: [new(locality.Id, 12.25m), new(city.Id, 3m)]);
        Assert.True((await ApplyAsync(firstPatch)).IsSuccess);
        Assert.True((await ApplyAsync(firstPatch)).IsSuccess);
        await using (var read = new AppDbContext(options))
        {
            var rows = await read.JobLocations.AsNoTracking().Where(location => location.JobPostingId == job.Id).ToListAsync();
            Assert.Equal(2, rows.Count);
            var primary = Assert.Single(rows, location => location.IsPrimary);
            Assert.Equal(locality.Id, primary.GeographyId);
            Assert.Equal(12.25m, primary.CandidateRadiusKm);
            Assert.Contains(rows, location => location.Id == original.Id && location.AddressLine1 == original.AddressLine1);
        }

        var secondPatch = firstPatch with { Locations = [new(postalCode.Id, 5m)] };
        var results = await Task.WhenAll(ApplyAsync(firstPatch), ApplyAsync(secondPatch));
        Assert.All(results, result => Assert.True(result.IsSuccess));
        await using (var read = new AppDbContext(options))
        {
            var rows = await read.JobLocations.AsNoTracking().Where(location => location.JobPostingId == job.Id).ToListAsync();
            var primary = Assert.Single(rows, location => location.IsPrimary);
            if (primary.GeographyId == locality.Id)
                Assert.Equal(new Guid?[] { city.Id, locality.Id }.Order(), rows.Select(location => location.GeographyId).Order());
            else
                Assert.Equal(postalCode.Id, Assert.Single(rows).GeographyId);
        }

        Assert.True((await ApplyAsync(firstPatch with { Locations = [] })).IsSuccess);
        await using var final = new AppDbContext(options);
        Assert.Empty(await final.JobLocations.Where(location => location.JobPostingId == job.Id).ToListAsync());

        async Task<UpdateJobDraftResult> ApplyAsync(UpdateJobDraftRequest request)
        {
            await using var context = new AppDbContext(options);
            var store = new EfJobLocationRepository(context, new EfJobPublicationStore(context));
            var service = new UpdateJobDraftService(new EfOrganisationRepository(context),
                new EfOrganisationMembershipRepository(context), new EfJobPostingRepository(context),
                new EfJobPostingRoleRepository(context), new EfTaxonomyLookupRepository(context), store,
                NullLogger<UpdateJobDraftService>.Instance);
            return await service.UpdateAsync(request);
        }
    }
}
