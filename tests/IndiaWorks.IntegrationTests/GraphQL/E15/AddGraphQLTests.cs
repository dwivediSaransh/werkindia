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

public sealed class AddGraphQLTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public AddGraphQLTests(WebApplicationFactory<Program> factory)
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
    public async Task BatchOrganisations_EmptyIds_ReturnsEmptyList()
    {
        var request = new
        {
            query = @"query {
                batchOrganisations(ids: []) {
                    id
                    legalName
                }
            }"
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var data = body.GetProperty("data").GetProperty("batchOrganisations");
        Assert.Equal(0, data.GetArrayLength());
    }

    [Fact]
    public async Task BatchJobPostings_EmptyIds_ReturnsEmptyList()
    {
        var request = new
        {
            query = @"query {
                batchJobPostings(ids: []) {
                    id
                    title
                    status
                }
            }"
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var data = body.GetProperty("data").GetProperty("batchJobPostings");
        Assert.Equal(0, data.GetArrayLength());
    }

    [Fact]
    public async Task BatchCandidateProfiles_EmptyIds_ReturnsEmptyList()
    {
        var request = new
        {
            query = @"query {
                batchCandidateProfiles(ids: []) {
                    id
                    displayName
                    profileStatus
                    visibilityStatus
                    discoverabilityStatus
                }
            }"
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var data = body.GetProperty("data").GetProperty("batchCandidateProfiles");
        Assert.Equal(0, data.GetArrayLength());
    }

    [Fact]
    public async Task BatchTaxonomy_EmptyIds_ReturnsEmptyList()
    {
        var request = new
        {
            query = @"query {
                batchRoles(ids: []) {
                    id
                    canonicalName
                    slug
                }
                batchSkills(ids: []) {
                    id
                    code
                    name
                }
                batchGeographies(ids: []) {
                    id
                    type
                    name
                }
            }"
        };

        var response = await _client.PostAsJsonAsync("/graphql", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var data = body.GetProperty("data");
        Assert.Equal(0, data.GetProperty("batchRoles").GetArrayLength());
        Assert.Equal(0, data.GetProperty("batchSkills").GetArrayLength());
        Assert.Equal(0, data.GetProperty("batchGeographies").GetArrayLength());
    }

    [Fact]
    public async Task CandidateProfilePayload_ExcludesSensitiveContactAndIdentityData()
    {
        // AC5: Verify that the CandidateProfileDataLoaderPayload contains no phone, email, Aadhaar, PAN
        var payloadType = typeof(IndiaWorks.Api.GraphQL.E15.Types.CandidateProfileDataLoaderPayload);
        var properties = payloadType.GetProperties();

        var propertyNames = properties.Select(p => p.Name.ToLowerInvariant()).ToList();
        Assert.DoesNotContain("phone", propertyNames);
        Assert.DoesNotContain("email", propertyNames);
        Assert.DoesNotContain("aadhaar", propertyNames);
        Assert.DoesNotContain("pan", propertyNames);
        Assert.DoesNotContain("contact", propertyNames);
        Assert.DoesNotContain("password", propertyNames);
        Assert.DoesNotContain("token", propertyNames);
    }
}
