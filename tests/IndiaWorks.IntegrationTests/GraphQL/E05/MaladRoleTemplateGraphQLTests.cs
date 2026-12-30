using System.Net.Http.Json;
using System.Text.Json;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.Infrastructure.Persistence.Seed;
using IndiaWorks.IntegrationTests.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Path = System.IO.Path;

namespace IndiaWorks.IntegrationTests.GraphQL.E05;

public sealed class MaladRoleTemplateGraphQLTests(SqlServerContainerFixture database)
    : IClassFixture<SqlServerContainerFixture>
{
    [Fact]
    public async Task EmployerCanPreviewSeededPilotSuggestionsWithoutWritingJobRequirements()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureLogging(logging => logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning));
            builder.ConfigureServices(services => services.AddScoped(_ => new AppDbContext(
                new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(database.ConnectionString).Options)));
        });
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var fixtureConnection = new SqlConnectionStringBuilder(database.ConnectionString);
        var actualConnection = context.Database.GetDbConnection();
        Assert.True(actualConnection.DataSource == fixtureConnection.DataSource &&
            actualConnection.Database == database.DatabaseName,
            "The GraphQL fixture must use the disposable SQL database.");
        await context.Database.MigrateAsync();
        foreach (var file in new[]
        {
            "seed-core-job-families-and-canonical-roles.json",
            "seed-malad-pilot-taxonomy.json"
        })
        {
            var seed = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, file));
            await CreateVersionedTaxonomySeedImporter.SeedAsync(context, seed);
        }

        var chauffeurId = await RoleIdAsync("private-chauffeur");
        var helperId = await RoleIdAsync("domestic-helper");
        var courierId = await RoleIdAsync("courier-driver");
        const string query = """
            query PreviewTemplate($roleId: Long!) {
              roleTemplateDefaultRequirements(roleId: $roleId) {
                isSuccess roleId errorCode
                defaultRequirements { requirementType value level gate question }
              }
            }
            """;
        using var client = factory.CreateClient();
        var anonymous = await ReadAsync(chauffeurId);
        var denial = Assert.Single(anonymous.GetProperty("errors").EnumerateArray());
        Assert.Equal("UNAUTHENTICATED", denial.GetProperty("extensions").GetProperty("code").GetString());

        client.SignIn(factory, Guid.NewGuid(), "Employer");
        await AssertOptionalPreviewAsync(chauffeurId, "Defensive driving");
        await AssertOptionalPreviewAsync(helperId, "Household cleaning");

        var unconfigured = Payload(await ReadAsync(courierId));
        Assert.False(unconfigured.GetProperty("isSuccess").GetBoolean());
        Assert.Equal("ROLE_TEMPLATE_NOT_CONFIGURED", unconfigured.GetProperty("errorCode").GetString());
        Assert.Empty(unconfigured.GetProperty("defaultRequirements").EnumerateArray());
        Assert.False(await context.JobPostings.AnyAsync());
        Assert.False(await context.JobSkillRequirements.AnyAsync());

        Task<long> RoleIdAsync(string slug) => context.Roles.AsNoTracking()
            .Where(role => role.Slug == slug).Select(role => role.Id).SingleAsync();

        async Task<JsonElement> ReadAsync(long roleId)
        {
            using var response = await client.PostAsJsonAsync("/graphql", new
            {
                query,
                variables = new { roleId }
            });
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }

        async Task AssertOptionalPreviewAsync(long roleId, string expectedSkill)
        {
            var preview = Payload(await ReadAsync(roleId));
            Assert.True(preview.GetProperty("isSuccess").GetBoolean(),
                preview.GetProperty("errorCode").GetString());
            Assert.Equal(roleId, preview.GetProperty("roleId").GetInt64());
            var suggestions = preview.GetProperty("defaultRequirements").EnumerateArray().ToArray();
            Assert.Equal(3, suggestions.Length);
            Assert.Contains(suggestions, item => item.GetProperty("value").GetString() == expectedSkill);
            Assert.All(suggestions, suggestion =>
            {
                Assert.Equal("Skill", suggestion.GetProperty("requirementType").GetString());
                Assert.Equal("Optional", suggestion.GetProperty("level").GetString());
                Assert.Equal("None", suggestion.GetProperty("gate").GetString());
                Assert.Equal(JsonValueKind.Null, suggestion.GetProperty("question").ValueKind);
            });
        }

        static JsonElement Payload(JsonElement response)
        {
            Assert.False(response.TryGetProperty("errors", out _));
            return response.GetProperty("data").GetProperty("roleTemplateDefaultRequirements");
        }
    }
}
