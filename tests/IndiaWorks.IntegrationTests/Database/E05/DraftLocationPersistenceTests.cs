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
    public async Task CreateDraft_ValidatesAndPersistsLocationsRoleAndRequirementsTogether()
    {
        await using var provider = CreateProvider();
        var employer = UserAccount.Create("Draft creation test owner");
        var organisation = Organisation.Create("Draft creation test employer");
        var membership = OrganisationMembership.Create(organisation.Id, employer.Id, OrganisationRole.Owner);
        var city = Geography.Create(GeographyType.City, "Draft creation city");
        var locality = Geography.Create(GeographyType.Locality, "Draft creation locality", parentId: city.Id);
        var pin = Geography.Create(GeographyType.Pin, "Draft creation postal area", parentId: locality.Id);
        var version = TaxonomyVersion.Create("99.0.92", DateTime.UtcNow, TaxonomyVersionStatus.Active);
        Role role;
        Skill skill;
        Skill inactiveSkill;
        CredentialType credential;
        AssetType asset;
        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
            db.AddRange(employer, organisation, membership, city, locality, pin, version);
            await db.SaveChangesAsync();
            var family = JobFamily.Create("DRAFT-DELIVERY", "Draft test delivery", version.Id);
            db.JobFamilies.Add(family);
            await db.SaveChangesAsync();
            role = Role.Create("Draft test driver", "draft-test-driver", family.Id, version.Id);
            skill = Skill.Create("DRAFT-NAVIGATION", "Navigation", version.Id);
            inactiveSkill = Skill.Create("DRAFT-ARCHIVED", "Archived skill", version.Id, isActive: false);
            credential = CredentialType.Create("DRAFT-LICENCE", "Driving licence", version.Id);
            asset = AssetType.Create("DRAFT-VEHICLE", "Vehicle", version.Id);
            db.AddRange(role, skill, inactiveSkill, credential, asset);
            await db.SaveChangesAsync();
        }

        var requirements = new DraftJobRequirementsInput(
            Experience: new(DraftExperiencePolicy.Experienced, MinMonths: 12, MaxMonths: 36),
            Education: [new("secondary", "general")],
            Languages: [new("mr", "fluent")],
            Skills: [new(skill.Id, "intermediate", 6)],
            Credentials: [new(credential.Id, Gate: ApplicationGate.Block)],
            Assets: [new(asset.Id, RequirementLevel.Optional, ApplicationGate.None)]);
        var request = new CreateJobDraftRequest(organisation.Id, employer.Id, "Driver", "Local work",
            EngagementMode.FullTime, role.Id, Locations: [new(pin.Id, 12.25m), new(city.Id)],
            Requirements: requirements);
        Guid jobId;
        await using (var scope = provider.CreateAsyncScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<CreateJobDraftService>();
            var invalid = await service.CreateAsync(request with
            {
                Locations = [new(pin.Id), new(Guid.NewGuid())],
            });
            Assert.False(invalid.IsSuccess);
            Assert.Equal("VALIDATION_FAILED", invalid.ErrorCode);
            Assert.Null(invalid.JobPostingId);

            var inactive = await service.CreateAsync(request with
            {
                Requirements = requirements with { Skills = [new(inactiveSkill.Id)] },
            });
            Assert.False(inactive.IsSuccess);
            Assert.Equal("VALIDATION_FAILED", inactive.ErrorCode);
            Assert.Null(inactive.JobPostingId);

            var invalidGate = await service.CreateAsync(request with
            {
                Requirements = requirements with
                {
                    Languages = [new("mr", Level: RequirementLevel.Preferred, Gate: ApplicationGate.Block)],
                },
            });
            Assert.False(invalidGate.IsSuccess);
            Assert.Equal("VALIDATION_FAILED", invalidGate.ErrorCode);

            var created = await service.CreateAsync(request);
            Assert.True(created.IsSuccess, created.ErrorMessage);
            jobId = Assert.IsType<Guid>(created.JobPostingId);
        }

        await using var verification = provider.CreateAsyncScope();
        var verifiedDb = verification.ServiceProvider.GetRequiredService<AppDbContext>();
        var job = await verifiedDb.JobPostings.AsNoTracking()
            .Include(posting => posting.JobLocations)
            .Include(posting => posting.JobExperienceRequirements)
            .Include(posting => posting.JobEducationRequirements)
            .Include(posting => posting.JobLanguageRequirements)
            .Include(posting => posting.JobSkillRequirements)
            .Include(posting => posting.JobCredentialRequirements)
            .Include(posting => posting.JobAssetRequirements)
            .AsSplitQuery()
            .SingleAsync(posting => posting.OrganisationId == organisation.Id);
        Assert.Equal(jobId, job.Id);
        Assert.Equal(DraftStatus.Draft, job.Status);
        Assert.Equal(2, job.JobLocations.Count);
        var primary = Assert.Single(job.JobLocations, location => location.IsPrimary);
        Assert.Equal(pin.Id, primary.GeographyId);
        Assert.Equal(12.25m, primary.CandidateRadiusKm);
        var secondary = Assert.Single(job.JobLocations, location => !location.IsPrimary);
        Assert.Equal(city.Id, secondary.GeographyId);
        Assert.Null(secondary.CandidateRadiusKm);
        var savedRole = await verifiedDb.JobPostingRoles.SingleAsync(postingRole => postingRole.JobPostingId == jobId);
        Assert.Equal(role.Id, savedRole.RoleId);
        var savedExperience = Assert.Single(job.JobExperienceRequirements);
        Assert.Equal("EXPERIENCED", savedExperience.Policy);
        Assert.Equal(12, savedExperience.MinMonths);
        Assert.Equal(36, savedExperience.MaxMonths);
        var savedEducation = Assert.Single(job.JobEducationRequirements);
        Assert.Equal("SECONDARY", savedEducation.EducationLevelCode);
        Assert.Equal("GENERAL", savedEducation.CourseCode);
        var savedLanguage = Assert.Single(job.JobLanguageRequirements);
        Assert.Equal("MR", savedLanguage.LanguageCode);
        Assert.Equal("FLUENT", savedLanguage.MinProficiency);
        var savedSkill = Assert.Single(job.JobSkillRequirements);
        Assert.Equal(skill.Id, savedSkill.SkillId);
        Assert.Equal("INTERMEDIATE", savedSkill.MinProficiency);
        Assert.Equal(6, savedSkill.MinMonthsExperience);
        var savedCredential = Assert.Single(job.JobCredentialRequirements);
        Assert.Equal(credential.Id, savedCredential.CredentialTypeId);
        Assert.Equal(ApplicationGate.Block, savedCredential.ApplicationGate);
        var savedAsset = Assert.Single(job.JobAssetRequirements);
        Assert.Equal(asset.Id, savedAsset.AssetTypeId);
        Assert.Equal(ApplicationGate.None, savedAsset.ApplicationGate);
    }

    [Fact]
    public async Task PublicationTerms_PreserveStructuredLocationsAndAllowLegacyCityChanges()
    {
        await using var provider = CreateProvider();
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
            var savedDetails = Assert.IsType<JobPublicationDetails>(details);
            Assert.Equal(city.Id, savedDetails.GeographyId);
            Assert.Collection(savedDetails.Locations,
                first => Assert.Equal(new JobDraftLocationDetails(pin.Id, pin.Name, GeographyType.Pin, 5m, true), first),
                second => Assert.Equal(new JobDraftLocationDetails(locality.Id, locality.Name, GeographyType.Locality, null, false), second));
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
            var postings = new EfJobPostingRepository(context);
            var taxonomy = new EfTaxonomyLookupRepository(context);
            var service = new UpdateJobDraftService(new EfOrganisationRepository(context),
                new EfOrganisationMembershipRepository(context), postings,
                new EfJobPostingRoleRepository(context), taxonomy, store, taxonomy, postings,
                NullLogger<UpdateJobDraftService>.Instance);
            return await service.UpdateAsync(request);
        }
    }

    [Fact]
    public async Task RequirementsPatch_ReconcilesInPlaceAndDistinguishesOmittedGroupsFromClears()
    {
        await using var provider = CreateProvider();
        var employer = UserAccount.Create("Requirements patch owner");
        var organisation = Organisation.Create("Requirements patch organisation");
        var membership = OrganisationMembership.Create(organisation.Id, employer.Id, OrganisationRole.Owner);
        var job = JobPosting.Create(organisation.Id, "Driver", "Local work", EngagementMode.FullTime);
        var version = TaxonomyVersion.Create("99.0.93", DateTime.UtcNow, TaxonomyVersionStatus.Active);
        var language = JobLanguageRequirement.Create(job.Id, "mr");
        var education = JobEducationRequirement.Create(job.Id, "SECONDARY");
        Skill navigation;
        Skill inspection;
        JobSkillRequirement originalSkill;
        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.MigrateAsync();
            db.AddRange(employer, organisation, membership, job, version);
            await db.SaveChangesAsync();
            navigation = Skill.Create("PATCH-NAVIGATION", "Navigation", version.Id);
            inspection = Skill.Create("PATCH-INSPECTION", "Vehicle inspection", version.Id);
            var credential = CredentialType.Create("PATCH-LICENCE", "Driving licence", version.Id);
            var asset = AssetType.Create("PATCH-VEHICLE", "Vehicle", version.Id);
            db.AddRange(navigation, inspection, credential, asset);
            await db.SaveChangesAsync();

            originalSkill = JobSkillRequirement.Create(job.Id, navigation.Id);
            db.AddRange(originalSkill, language, education,
                JobExperienceRequirement.Create(job.Id, "EXPERIENCED", 12),
                JobCredentialRequirement.Create(job.Id, credential.Id),
                JobAssetRequirement.Create(job.Id, asset.Id));
            await db.SaveChangesAsync();
        }

        var patch = new UpdateJobDraftRequest(job.Id, organisation.Id, employer.Id,
            Requirements: new(Experience: new(DraftExperiencePolicy.Fresher),
                Languages: [new(" mr ", "fluent"), new("hi")],
                Skills: [new(navigation.Id, "advanced", 18), new(inspection.Id)],
                Assets: []));
        var invalid = await ApplyAsync(patch with
        {
            Title = "Must not persist",
            Requirements = new(Skills: [new(long.MaxValue)]),
        });
        Assert.False(invalid.IsSuccess);
        Assert.Equal("VALIDATION_FAILED", invalid.ErrorCode);

        var applied = await Task.WhenAll(ApplyAsync(patch), ApplyAsync(patch));
        Assert.All(applied, result => Assert.True(result.IsSuccess, result.ErrorMessage));
        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal("Driver", await db.JobPostings.Where(row => row.Id == job.Id).Select(row => row.Title).SingleAsync());
            var languages = await db.JobLanguageRequirements.Where(row => row.JobPostingId == job.Id).ToListAsync();
            Assert.Equal(2, languages.Count);
            Assert.Equal(language.Id, Assert.Single(languages, row => row.LanguageCode == "MR").Id);
            Assert.Equal("FLUENT", languages.Single(row => row.Id == language.Id).MinProficiency);
            var skills = await db.JobSkillRequirements.Where(row => row.JobPostingId == job.Id).ToListAsync();
            Assert.Equal(2, skills.Count);
            var updatedSkill = Assert.Single(skills, row => row.SkillId == navigation.Id);
            Assert.Equal(originalSkill.Id, updatedSkill.Id);
            Assert.Equal("ADVANCED", updatedSkill.MinProficiency);
            Assert.Equal(18, updatedSkill.MinMonthsExperience);
            var experience = await db.JobExperienceRequirements.SingleAsync(row => row.JobPostingId == job.Id);
            Assert.Equal("FRESHER", experience.Policy);
            Assert.Equal(0, experience.MinMonths);
            Assert.Equal(education.Id, (await db.JobEducationRequirements.SingleAsync(row => row.JobPostingId == job.Id)).Id);
            Assert.Equal(1, await db.JobCredentialRequirements.CountAsync(row => row.JobPostingId == job.Id));
            Assert.False(await db.JobAssetRequirements.AnyAsync(row => row.JobPostingId == job.Id));
        }

        var cleared = await ApplyAsync(patch with
        {
            Requirements = new(Experience: new(DraftExperiencePolicy.Any), Skills: []),
        });
        Assert.True(cleared.IsSuccess, cleared.ErrorMessage);
        await using var verification = provider.CreateAsyncScope();
        var saved = verification.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await saved.JobExperienceRequirements.AnyAsync(row => row.JobPostingId == job.Id));
        Assert.False(await saved.JobSkillRequirements.AnyAsync(row => row.JobPostingId == job.Id));
        Assert.Equal(2, await saved.JobLanguageRequirements.CountAsync(row => row.JobPostingId == job.Id));
        Assert.Equal(1, await saved.JobCredentialRequirements.CountAsync(row => row.JobPostingId == job.Id));

        async Task<UpdateJobDraftResult> ApplyAsync(UpdateJobDraftRequest request)
        {
            await using var scope = provider.CreateAsyncScope();
            return await scope.ServiceProvider.GetRequiredService<UpdateJobDraftService>().UpdateAsync(request);
        }
    }

    private ServiceProvider CreateProvider()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:IndiaWorksDb"] = database.ConnectionString,
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddIndiaWorksInfrastructure(configuration);
        services.AddIndiaWorksApplication();
        return services.BuildServiceProvider();
    }
}
