using System.Net;
using System.Net.Http.Json;
using IndiaWorks.Contracts.Health;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.IntegrationTests.Database;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.IntegrationTests.Operations;

public sealed class ReadinessEndpointTests(SqlServerContainerFixture fixture)
    : IClassFixture<SqlServerContainerFixture>
{
    [Fact]
    public async Task Readiness_requires_the_matching_schema_and_liveness_stays_independent()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("ConnectionStrings:IndiaWorksDb", fixture.ConnectionString));
        using var client = factory.CreateClient();

        await AssertReadinessAsync(client, HttpStatusCode.ServiceUnavailable, "not-ready");
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);

        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(fixture.ConnectionString).Options;
        await using var db = new AppDbContext(options);
        await db.Database.MigrateAsync();
        await AssertReadinessAsync(client, HttpStatusCode.OK, "ready");
    }

    private static async Task AssertReadinessAsync(HttpClient client, HttpStatusCode expectedCode, string expectedStatus)
    {
        foreach (var route in new[] { "/ready", "/health/ready" })
        {
            using var response = await client.GetAsync(route);
            Assert.Equal(expectedCode, response.StatusCode);
            Assert.True(response.Headers.CacheControl?.NoStore);
            var body = await response.Content.ReadFromJsonAsync<ServiceReadinessResponse>();
            Assert.NotNull(body);
            Assert.Equal(expectedStatus, body.Status);
        }
    }
}
