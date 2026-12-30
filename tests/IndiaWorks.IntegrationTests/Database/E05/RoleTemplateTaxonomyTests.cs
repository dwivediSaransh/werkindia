using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E03;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.Infrastructure.Persistence.Repositories.E05;
using Microsoft.EntityFrameworkCore;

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

        var service = new RoleTemplateDefaultRequirementService(new EfRoleTemplateTaxonomyReader(context));
        var request = new RoleTemplateDefaultRequirementRequest(driver.Id, lightVehicle.Id, contextForDriver.Id);
        await AssertNoRequirementsAsync(request, "ROLE_TEMPLATE_NOT_CONFIGURED");
        await AssertNoRequirementsAsync(request with { RoleId = inactiveRole.Id }, "ROLE_NOT_FOUND");
        await AssertNoRequirementsAsync(request with { SpecialisationId = foreignSpecialisation.Id }, "SPECIALISATION_NOT_FOUND");
        await AssertNoRequirementsAsync(request with { WorkContextId = inactiveContext.Id }, "WORK_CONTEXT_NOT_FOUND");
        await AssertNoRequirementsAsync(request with { WorkContextId = foreignContext.Id }, "WORK_CONTEXT_NOT_FOUND");

        async Task AssertNoRequirementsAsync(RoleTemplateDefaultRequirementRequest selection, string code)
        {
            var result = await service.ExecuteAsync(selection);
            Assert.False(result.IsSuccess);
            Assert.Equal(code, result.ErrorCode);
            Assert.Empty(result.DefaultRequirements);
        }
    }
}
