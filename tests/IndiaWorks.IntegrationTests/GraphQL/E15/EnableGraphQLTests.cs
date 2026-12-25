using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace IndiaWorks.IntegrationTests.GraphQL.E15;

public sealed class EnableGraphQLTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public EnableGraphQLTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services => services.AddSingleton<IndiaWorks.Application.Features.E13.Create.IAdminAuditStore, TestAdminAuditStore>());
            builder.ConfigureAppConfiguration((context, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["IndiaWorks:Security:PlatformAdminUserIds:0"] = Guid.Parse("99999999-1111-4222-8333-444444444444").ToString(),
                    ["ConnectionStrings:IndiaWorksDb"] = "Server=localhost;Database=IndiaWorks_Test;Trusted_Connection=True;TrustServerCertificate=True;"
                });
            });
        });
        _client = _factory.CreateClient();
        _client.SignIn(_factory, Guid.Parse("99999999-1111-4222-8333-444444444444"), "Admin");
    }

    [Fact]
    public async Task GraphQLProtectionStatus_ReturnsConfiguredLimitsAndReadiness()
    {
        var request = new
        {
            query = @"query {
                graphQLProtectionStatus {
                    environment
                    introspectionAllowed
                    maxAllowedExecutionDepth
                    maxAllowedCost
                    executionTimeoutSeconds
                    persistedOperationsEnabled
                    requireOperationHashes
                }
            }"
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var data = body.GetProperty("data").GetProperty("graphQLProtectionStatus");

        Assert.True(data.GetProperty("maxAllowedExecutionDepth").GetInt32() > 0);
        Assert.True(data.GetProperty("maxAllowedCost").GetInt32() > 0);
        Assert.True(data.GetProperty("executionTimeoutSeconds").GetInt32() > 0);
        Assert.True(data.GetProperty("persistedOperationsEnabled").GetBoolean());
    }

    [Fact]
    public async Task ValidateTrustedOperation_WithValidHash_ReturnsTrusted()
    {
        var validHash = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";
        var request = new
        {
            query = @"query ValidateOp($input: ValidateTrustedOperationInput!) {
                validateTrustedOperation(input: $input) {
                    operationId
                    isTrusted
                    status
                    reason
                }
            }",
            variables = new
            {
                input = new
                {
                    operationId = "op-job-search",
                    operationName = "JobSearchQuery",
                    queryHash = validHash
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var result = body.GetProperty("data").GetProperty("validateTrustedOperation");

        Assert.Equal("op-job-search", result.GetProperty("operationId").GetString());
        Assert.True(result.GetProperty("isTrusted").GetBoolean());
        Assert.Equal("TRUSTED", result.GetProperty("status").GetString());
    }

    [Fact]
    public async Task ValidateTrustedOperation_EmptyOperationId_ReturnsInvalidInput()
    {
        var request = new
        {
            query = @"query ValidateOp($input: ValidateTrustedOperationInput!) {
                validateTrustedOperation(input: $input) {
                    operationId
                    isTrusted
                    status
                    reason
                }
            }",
            variables = new
            {
                input = new
                {
                    operationId = "",
                    operationName = "EmptyOp",
                    queryHash = (string?)null
                }
            }
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var result = body.GetProperty("data").GetProperty("validateTrustedOperation");

        Assert.False(result.GetProperty("isTrusted").GetBoolean());
        Assert.Equal("INVALID_INPUT", result.GetProperty("status").GetString());
    }

    [Fact]
    public void GraphQLProtectionPayloads_DoNotExposeSecrets()
    {
        // AC5: Verify that protection payloads expose no database credentials or secret keys
        var statusType = typeof(IndiaWorks.Api.GraphQL.E15.Types.GraphQLProtectionStatusPayload);
        var trustedType = typeof(IndiaWorks.Api.GraphQL.E15.Types.ValidateTrustedOperationPayload);

        foreach (var t in new[] { statusType, trustedType })
        {
            foreach (var p in t.GetProperties())
            {
                var name = p.Name.ToLowerInvariant();
                Assert.DoesNotContain("secret", name);
                Assert.DoesNotContain("password", name);
                Assert.DoesNotContain("key", name.Replace("requireoperationhashes", ""));
                Assert.DoesNotContain("connection", name);
            }
        }
    }
}
