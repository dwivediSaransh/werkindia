using System.Net;
using System.Net.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace IndiaWorks.IntegrationTests.Security;

public sealed class ProductionSecurityIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ProductionSecurityIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["IndiaWorks:Jwt:SigningKey"] = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)),
                    ["ConnectionStrings:IndiaWorksDb"] = "Server=localhost;Database=IndiaWorks_Test;Trusted_Connection=True;TrustServerCertificate=True;",
                    ["IndiaWorks:Cors:AllowedOrigins:0"] = "https://indiaworks.in",
                    ["IndiaWorks:Cors:AllowedOrigins:1"] = "https://app.indiaworks.in"
                });
            });
        });
    }

    [Fact]
    public async Task Response_Includes_Csp_Baseline_And_Security_Headers()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.Contains("Content-Security-Policy"), "Content-Security-Policy header is missing.");
        var csp = string.Join(" ", response.Headers.GetValues("Content-Security-Policy"));
        Assert.Contains("default-src 'self'", csp);
        Assert.Contains("frame-ancestors 'none'", csp);
        Assert.Contains("object-src 'none'", csp);

        Assert.True(response.Headers.Contains("X-Content-Type-Options"), "X-Content-Type-Options header is missing.");
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").First());

        Assert.True(response.Headers.Contains("X-Frame-Options"), "X-Frame-Options header is missing.");
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").First());

        Assert.True(response.Headers.Contains("Referrer-Policy"), "Referrer-Policy header is missing.");
        Assert.Equal("strict-origin-when-cross-origin", response.Headers.GetValues("Referrer-Policy").First());

        Assert.True(response.Headers.Contains("Permissions-Policy"), "Permissions-Policy header is missing.");
        Assert.False(response.Headers.Contains("X-Powered-By"), "X-Powered-By header must be omitted.");
        Assert.False(response.Headers.Contains("Server"), "Server header must be omitted.");
    }

    [Theory]
    [InlineData("https://indiaworks.in")]
    [InlineData("https://app.indiaworks.in")]
    public async Task Cors_Allows_Explicit_Origins_With_Credentials(string allowedOrigin)
    {
        var client = _factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Options, "/health");
        request.Headers.Add("Origin", allowedOrigin);
        request.Headers.Add("Access-Control-Request-Method", "GET");

        var response = await client.SendAsync(request);

        Assert.True(response.Headers.Contains("Access-Control-Allow-Origin"),
            $"Expected Access-Control-Allow-Origin for {allowedOrigin}");
        Assert.Equal(allowedOrigin, response.Headers.GetValues("Access-Control-Allow-Origin").First());

        Assert.True(response.Headers.Contains("Access-Control-Allow-Credentials"),
            "Expected Access-Control-Allow-Credentials for explicit origin");
        Assert.Equal("true", response.Headers.GetValues("Access-Control-Allow-Credentials").First());

        // Must not be wildcard
        Assert.NotEqual("*", response.Headers.GetValues("Access-Control-Allow-Origin").First());
    }

    [Fact]
    public async Task Cors_Rejects_Unauthorized_Origin()
    {
        var client = _factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Options, "/health");
        request.Headers.Add("Origin", "https://malicious-site.example.com");
        request.Headers.Add("Access-Control-Request-Method", "GET");

        var response = await client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"),
            "Unauthorized origin must not receive Access-Control-Allow-Origin header.");
    }

    [Fact]
    public async Task Hsts_Header_Present_In_Production_Environment()
    {
        var prodFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("IndiaWorks:Jwt:SigningKey", Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)));
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["IndiaWorks:Jwt:SigningKey"] = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)),
                    ["ConnectionStrings:IndiaWorksDb"] = "Server=localhost;Database=IndiaWorks_Test;Trusted_Connection=True;TrustServerCertificate=True;"
                });
            });
        });

        var client = prodFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        var response = await client.GetAsync("/health");

        Assert.True(response.Headers.Contains("Strict-Transport-Security"),
            "Strict-Transport-Security must be emitted in Production.");
        var hsts = response.Headers.GetValues("Strict-Transport-Security").First();
        Assert.Contains("max-age=", hsts);
        Assert.Contains("includeSubDomains", hsts);
    }
}
