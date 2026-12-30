using IndiaWorks.Application;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E05;
using IndiaWorks.Infrastructure;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.Infrastructure.Persistence.Repositories.E02;
using IndiaWorks.Infrastructure.Persistence.Repositories.E03;
using IndiaWorks.Infrastructure.Persistence.Repositories.E05;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace IndiaWorks.IntegrationTests.Database.E05;

public sealed class DraftLocationPersistenceTests(SqlServerContainerFixture database)
    : IClassFixture<SqlServerContainerFixture>
{
    [Fact]
    public async Task PublicationTerms_PreserveStructuredLocationsAndAllowLegacyCityChanges()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:IndiaWorksDb"] = database.ConnectionString,
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddIndiaWorksInfrastructure(configuration);
        services.AddIndiaWorksApplication();
        await using var provider = services.BuildServiceProvider();

        var employer = UserAccount.Create("Terms test owner");
        var organisation = Organisation.Create("Terms employer");
        var membership = OrganisationMembership.Create(organisation.Id, employer.Id, OrganisationRole.Owner);
        var structured = JobPosting.Create(organisation.Id, "Driver", "Local work", EngagementMode.FullTime);
        var legacy = JobPosting.Create(organisation.Id, "Helper", "Local work", EngagementMode.FullTime);
        var city = Geography.Create(GeographyType.City, "First city");
        var otherCity = Geography.Create(GeographyType.City, "Second city");
        var locality = Geography.Create(GeographyType.Locality, "Neighbourhood", parentId: city.Id);
        var pin = Geography.Create(GeographyType.Pin, "Postal area", parentId: locality.Id);
        var primary = JobLocation.Create(structured.Id, pin.Id, candidateRadiusKm: 5m, isPrimary: true);
        var secondary = JobLocation.Create(structured.Id, locality.Id);
        var legacyLocation = JobLocation.Create(legacy.Id, city.Id, isPrimary: true);

        await using (var scope = provider.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await context.Database.MigrateAsync();
            context.AddRange(employer, organisation, membership, structured, legacy, city, otherCity,
                locality, pin, primary, secondary, legacyLocation);
            await context.SaveChangesAsync();
        }

        var request = new JobTermsRequest(structured.Id, organisation.Id, employer.Id, city.Id, 18_000m, 20_000m);
        await using (var scope = provider.CreateAsyncScope())
        {
            var workflow = scope.ServiceProvider.GetRequiredService<JobPublicationWorkflow>();
            var details = await workflow.DetailsAsync(structured.Id, organisation.Id, employer.Id, default);
            Assert.Equal(city.Id, Assert.IsType<JobPublicationDetails>(details).GeographyId);
            Assert.True((await workflow.SaveTermsAsync(request, default)).IsSuccess);

            var mismatched = await workflow.SaveTermsAsync(request with
            {
                GeographyId = otherCity.Id,
                MonthlySalaryMin = 19_000m,
            }, default);
            Assert.False(mismatched.IsSuccess);
            Assert.Equal("LOCATION_MANAGED_IN_DRAFT", mismatched.ErrorCode);
            Assert.True((await workflow.SaveTermsAsync(request with { JobPostingId = legacy.Id, GeographyId = otherCity.Id }, default)).IsSuccess);
        }

        await using var verify = provider.CreateAsyncScope();
        var databaseContext = verify.ServiceProvider.GetRequiredService<AppDbContext>();
        var locations = await databaseContext.JobLocations.AsNoTracking()
            .Where(location => location.JobPostingId == structured.Id).ToListAsync();
        Assert.Equal(2, locations.Count);
        var savedPrimary = Assert.Single(locations, location => location.IsPrimary);
        Assert.Equal(primary.Id, savedPrimary.Id);
        Assert.Equal(5m, savedPrimary.CandidateRadiusKm);
        Assert.Contains(locations, location => location.Id == secondary.Id);
        var savedLegacy = await databaseContext.JobLocations.SingleAsync(location => location.JobPostingId == legacy.Id);
        Assert.Equal(otherCity.Id, savedLegacy.GeographyId);
        var pay = await databaseContext.CompensationPackages.SingleAsync(package => package.JobPostingId == structured.Id);
        Assert.Equal(18_000m, pay.GrossMinAmount);
    }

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
