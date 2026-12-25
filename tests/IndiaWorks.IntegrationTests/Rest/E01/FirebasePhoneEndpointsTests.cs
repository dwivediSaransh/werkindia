using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using IndiaWorks.Application.Features.E01.Implement;
using IndiaWorks.Infrastructure.Auth;
using IndiaWorks.Infrastructure.Persistence;
using IndiaWorks.IntegrationTests.Database;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace IndiaWorks.IntegrationTests.Rest.E01;

public sealed class FirebasePhoneEndpointsTests(SqlServerContainerFixture database) : IClassFixture<SqlServerContainerFixture>
{
    private sealed class Verifier : IFirebasePhoneVerifier
    {
        public Task<FirebasePhoneVerification> VerifyAsync(string token, CancellationToken ct) => Task.FromResult(token == "verified-provider-token"
            ? new FirebasePhoneVerification(new("provider-subject", "+91" + new string('9', 10))) : new FirebasePhoneVerification(null, "UNAUTHENTICATED"));
    }
    private WebApplicationFactory<Program> Factory(bool enabled)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:IndiaWorksDb", database.ConnectionString);
            builder.ConfigureServices(services =>
            {
                services.Replace(ServiceDescriptor.Singleton(new FirebasePhoneOptions { Enabled = enabled }));
                services.Replace(ServiceDescriptor.Singleton<IFirebasePhoneVerifier>(enabled ? new Verifier() : new FirebasePhoneVerifier(new())));
            });
        });
    }
    [Fact]
    public async Task ExchangeCreatesServerOwnedAccountAndReusablePhoneIdentity()
    {
        database.ResetDatabase();
        await using (var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(database.ConnectionString).Options)) await db.Database.MigrateAsync();
        using var factory = Factory(true); using var client = factory.CreateClient();
        var clientAccountHint = Guid.NewGuid();
        var response = await client.PostAsJsonAsync("/api/auth/otp/firebase/exchange", new { idToken = "verified-provider-token", persona = "Employer", accountId = clientAccountHint, phoneNumber = "untrusted-client-value" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var account = body.GetProperty("accountId").GetGuid();
        Assert.NotEqual(clientAccountHint, account);
        Assert.Equal("FirebasePhone", body.GetProperty("provider").GetString());
        Assert.False(string.IsNullOrEmpty(body.GetProperty("accessToken").GetString()));
        Assert.False(string.IsNullOrEmpty(body.GetProperty("refreshTokenHash").GetString()));
        var again = await client.PostAsJsonAsync("/api/auth/otp/firebase/exchange", new { idToken = "verified-provider-token", persona = "Candidate" });
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        var repeated = await again.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(account, repeated.GetProperty("accountId").GetGuid());
        Assert.False(repeated.GetProperty("isNewAccount").GetBoolean());
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await context.UserAccounts.CountAsync());
        Assert.True((await context.LoginIdentifiers.SingleAsync()).Verified);
        Assert.Equal(2, await context.UserSessions.CountAsync());
    }
    [Theory]
    [InlineData("Admin", "verified-provider-token", 403)]
    [InlineData("Candidate", "invalid-token", 401)]
    [InlineData("Candidate", "", 400)]
    public async Task InvalidRequestsAreDeniedBeforePersistence(string persona, string token, int status)
    {
        using var factory = Factory(true); using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/otp/firebase/exchange", new { idToken = token, persona });
        Assert.Equal(status, (int)response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(body.TryGetProperty("accessToken", out _));
    }
    [Fact]
    public async Task DisabledConfigurationExposesNoConfigurationAndExchangeFailsClosed()
    {
        using var factory = Factory(false); using var client = factory.CreateClient();
        var config = await client.GetFromJsonAsync<JsonElement>("/api/auth/otp/firebase/config");
        Assert.False(config.GetProperty("enabled").GetBoolean());
        Assert.False(config.TryGetProperty("apiKey", out _));
        var response = await client.PostAsJsonAsync("/api/auth/otp/firebase/exchange", new { idToken = "synthetic", persona = "Candidate" });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }
    [Fact]
    public async Task ExchangeRateLimitHasStableCode()
    {
        using var factory = Factory(false); using var client = factory.CreateClient();
        HttpResponseMessage? response = null;
        for (var attempt = 0; attempt < 11; attempt++) response = await client.PostAsJsonAsync("/api/auth/otp/firebase/exchange", new { idToken = "synthetic" });
        Assert.Equal(HttpStatusCode.TooManyRequests, response!.StatusCode);
        Assert.Equal("RATE_LIMITED", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }
    [Fact]
    public async Task EnabledFirebaseRejectsLegacySmsWithoutSelectingAnotherSender()
    {
        using var factory = Factory(true); using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/otp/request", new { accountId = Guid.NewGuid(), purpose = "Login", normalizedIdentifier = "synthetic", channel = "Sms" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("FIREBASE_PHONE_REQUIRED", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }
    [Fact]
    public void EnabledMissingServerConfigurationFailsStartup()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.UseSetting("IndiaWorks:FirebasePhone:Enabled", "true"));
        Assert.Throws<InvalidOperationException>(() => factory.CreateClient());
    }
}
