using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E05;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.Infrastructure.Persistence.Repositories.E05;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace IndiaWorks.IntegrationTests.Database.E05;

public sealed class RoleTemplateTaxonomyTests(SqlServerContainerFixture database)
    : IClassFixture<SqlServerContainerFixture>
{
    [Fact]
    public async Task TemplatesRejectInactiveAndCrossRoleTaxonomyWithoutReturningCandidateGates()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(database.ConnectionString).Options;
        await using var context = new AppDbContext(options);
        await context.Database.MigrateAsync();

        var version = TaxonomyVersion.Create("99.0.91", DateTime.UtcNow, TaxonomyVersionStatus.Active);
        context.TaxonomyVersions.Add(version);
        await context.SaveChangesAsync();
        var family = JobFamily.Create("TEST-TEMPLATES", "Template test family", version.Id);
        context.JobFamilies.Add(family);
        await context.SaveChangesAsync();
        var driver = Role.Create("Template driver", "template-driver", family.Id, version.Id);
        var helper = Role.Create("Template helper", "template-helper", family.Id, version.Id);
        var inactiveRole = Role.Create("Retired template role", "inactive-template-role", family.Id, version.Id,
            isActive: false);
        context.Roles.AddRange(driver, helper, inactiveRole);
        await context.SaveChangesAsync();

        var lightVehicle = Specialisation.Create(driver.Id, "Template light vehicle", "TEST-LIGHT");
        var foreignSpecialisation = Specialisation.Create(helper.Id, "Different test specialisation", "TEST-HELP");
        var contextForDriver = WorkContext.Create(driver.Id, "TEST-LOCAL", "Template local work");
        var inactiveContext = WorkContext.Create(driver.Id, "TEST-OLD", "Template old context", isActive: false);
        var foreignContext = WorkContext.Create(helper.Id, "TEST-OTHER", "Template other work");
        context.AddRange(lightVehicle, foreignSpecialisation, contextForDriver, inactiveContext, foreignContext);
        await context.SaveChangesAsync();

        var service = ServiceFor(new Dictionary<string, string?>());
        var request = new RoleTemplateDefaultRequirementRequest(driver.Id, lightVehicle.Id, contextForDriver.Id);
        await AssertNoRequirementsAsync(request, "ROLE_TEMPLATE_NOT_CONFIGURED");
        await AssertNoRequirementsAsync(request with { RoleId = inactiveRole.Id }, "ROLE_NOT_FOUND");
        await AssertNoRequirementsAsync(request with { SpecialisationId = foreignSpecialisation.Id }, "SPECIALISATION_NOT_FOUND");
        await AssertNoRequirementsAsync(request with { WorkContextId = inactiveContext.Id }, "WORK_CONTEXT_NOT_FOUND");
        await AssertNoRequirementsAsync(request with { WorkContextId = foreignContext.Id }, "WORK_CONTEXT_NOT_FOUND");

        const string template = "IndiaWorks:RoleTemplates:0";
        var configured = new Dictionary<string, string?>
        {
            [template + ":TaxonomyVersion"] = "99.0.91",
            [template + ":RoleSlug"] = "template-driver",
            [template + ":SpecialisationCode"] = "TEST-LIGHT",
            [template + ":WorkContextCode"] = "TEST-LOCAL",
            [template + ":ReviewReference"] = "fixture-review",
            [template + ":Requirements:0:Type"] = "Skill",
            [template + ":Requirements:0:Value"] = "Fixture skill suggestion",
            [template + ":Requirements:0:Gate"] = "Block"
        };

        service = ServiceFor(configured);
        var reviewed = await service.ExecuteAsync(request);
        Assert.True(reviewed.IsSuccess, reviewed.ErrorCode);
        var item = Assert.Single(reviewed.DefaultRequirements);
        Assert.Equal("Fixture skill suggestion", item.Value);
        Assert.Equal(RequirementLevel.Optional, item.Level);
        Assert.Equal(ApplicationGate.None, item.Gate);

        await AssertNoRequirementsAsync(request with { WorkContextId = null }, "ROLE_TEMPLATE_NOT_CONFIGURED");
        await AssertNoRequirementsAsync(request with { SpecialisationId = foreignSpecialisation.Id }, "SPECIALISATION_NOT_FOUND");

        var otherVersion = new Dictionary<string, string?>(configured)
        {
            [template + ":TaxonomyVersion"] = "99.0.90"
        };
        service = ServiceFor(otherVersion);
        await AssertNoRequirementsAsync(request, "ROLE_TEMPLATE_NOT_CONFIGURED");

        var ambiguous = configured.Concat(configured.Select(entry =>
            KeyValuePair.Create("IndiaWorks:RoleTemplates:1" + entry.Key[template.Length..], entry.Value)));
        service = ServiceFor(ambiguous);
        await AssertNoRequirementsAsync(request, "ROLE_TEMPLATE_NOT_CONFIGURED");

        var unreviewed = new Dictionary<string, string?>(configured)
        {
            [template + ":ReviewReference"] = null
        };
        service = ServiceFor(unreviewed);
        await AssertNoRequirementsAsync(request, "ROLE_TEMPLATE_NOT_CONFIGURED");
        Assert.False(context.ChangeTracker.HasChanges());

        RoleTemplateDefaultRequirementService ServiceFor(IEnumerable<KeyValuePair<string, string?>> entries)
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(entries).Build();
            var catalogue = new ReviewedRoleTemplateCatalog(configuration);
            return new RoleTemplateDefaultRequirementService(new EfRoleTemplateTaxonomyReader(context, catalogue));
        }


        async Task AssertNoRequirementsAsync(RoleTemplateDefaultRequirementRequest selection, string code)
        {
            var result = await service.ExecuteAsync(selection);
            Assert.False(result.IsSuccess);
            Assert.Equal(code, result.ErrorCode);
            Assert.Empty(result.DefaultRequirements);
        }
    }
}
