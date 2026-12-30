using System.Net.Http.Headers;
using IndiaWorks.Application.Features.E01.Create;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace IndiaWorks.IntegrationTests;

/// <summary>Signs a deliberately chosen test actor through the real token contract; never infers identity from input.</summary>
internal static class TestIdentity
{
    public static void SignIn(this HttpClient client, WebApplicationFactory<Program> factory, Guid user, string persona = "Employer")
        => client.DefaultRequestHeaders.Authorization = Authorization(factory, user, persona);

    public static AuthenticationHeaderValue Authorization(WebApplicationFactory<Program> factory, Guid user, string persona = "Employer")
    {
        var settings = factory.Services.GetRequiredService<JwtSettings>();
        var result = new JwtTokenService(NullLogger<JwtTokenService>.Instance, settings)
            .CreateAccessToken(new CreateAccessTokenRequest(user, Guid.NewGuid(), persona));
        if (!result.IsSuccess) throw new InvalidOperationException("A test identity must be valid.");
        return new AuthenticationHeaderValue("Bearer", result.AccessToken);
    }
}
