using IndiaWorks.Application.Features.E01.Create;
using IndiaWorks.Application.Features.E01.Implement;
using IndiaWorks.Domain.E01;
using IndiaWorks.Infrastructure.Auth;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace IndiaWorks.Application.Tests.E01;

public sealed class FirebasePhoneSignInTests
{
    private readonly Mock<IFirebasePhoneVerifier> verifier = new();
    private readonly Mock<IAccountRegistrationRepository> accounts = new();
    private readonly Mock<IUserDeviceRepository> devices = new();
    private readonly Mock<IUserSessionRepository> sessions = new();
    private readonly Mock<IJwtTokenService> jwt = new();
    private readonly Guid accountId = Guid.NewGuid();
    private static string Phone => "+91" + new string('9', 10);
    private FirebasePhoneSignIn Service()
    {
        accounts.Setup(x => x.GetOrCreateAsync(Phone, OtpChannel.Sms, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RegisteredAccount(accountId, "Synthetic account", true));
        accounts.Setup(x => x.MarkVerifiedAsync(accountId, Phone, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        devices.Setup(x => x.AddAsync(It.IsAny<UserDevice>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        sessions.Setup(x => x.AddAsync(It.IsAny<UserSession>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        jwt.Setup(x => x.CreateAccessToken(It.IsAny<CreateAccessTokenRequest>())).Returns(AccessTokenResult.Ok("synthetic-session"));
        var complete = new CompleteAuthUseCase(devices.Object, sessions.Object, jwt.Object, NullLogger<CompleteAuthUseCase>.Instance);
        return new(verifier.Object, accounts.Object, complete);
    }
    [Theory]
    [InlineData("Candidate")]
    [InlineData("Employer")]
    public async Task VerifiedPhoneOwnsAccountAndJobleuSession(string persona)
    {
        verifier.Setup(x => x.VerifyAsync("provider-token", It.IsAny<CancellationToken>())).ReturnsAsync(new FirebasePhoneVerification(new("firebase-user", Phone)));
        var result = await Service().ExecuteAsync("provider-token", persona, default);
        Assert.True(result.IsSuccess);
        Assert.Equal(accountId, result.AccountId);
        Assert.Equal("FirebasePhone", result.Provider);
        accounts.Verify(x => x.MarkVerifiedAsync(accountId, Phone, It.IsAny<CancellationToken>()), Times.Once);
        jwt.Verify(x => x.CreateAccessToken(It.Is<CreateAccessTokenRequest>(r => r.Subject == accountId && r.Persona == persona)), Times.Once);
        sessions.Verify(x => x.AddAsync(It.Is<UserSession>(s => s.UserId == accountId), It.IsAny<CancellationToken>()), Times.Once);
    }
    [Theory]
    [InlineData("Admin")]
    [InlineData("Unknown")]
    public async Task ForbiddenPersonaDoesNotCallProviderOrCreateAccount(string persona)
    {
        var result = await Service().ExecuteAsync("provider-token", persona, default);
        Assert.Equal("FORBIDDEN", result.ErrorCode);
        verifier.VerifyNoOtherCalls(); accounts.Verify(x => x.GetOrCreateAsync(It.IsAny<string>(), It.IsAny<OtpChannel>(), It.IsAny<CancellationToken>()), Times.Never);
    }
    [Theory]
    [InlineData("UNAUTHENTICATED")]
    [InlineData("PHONE_AUTH_UNAVAILABLE")]
    [InlineData("FORBIDDEN")]
    public async Task FailedProviderDoesNotCreateAccountOrSession(string code)
    {
        verifier.Setup(x => x.VerifyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(new FirebasePhoneVerification(null, code));
        var result = await Service().ExecuteAsync("provider-token", "Candidate", default);
        Assert.Equal(code, result.ErrorCode);
        accounts.Verify(x => x.GetOrCreateAsync(It.IsAny<string>(), It.IsAny<OtpChannel>(), It.IsAny<CancellationToken>()), Times.Never);
        sessions.Verify(x => x.AddAsync(It.IsAny<UserSession>(), It.IsAny<CancellationToken>()), Times.Never);
    }
    [Fact]
    public async Task InvalidOrForeignPhoneFromPortIsRejected()
    {
        verifier.Setup(x => x.VerifyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(new FirebasePhoneVerification(new("firebase-user", "invalid")));
        Assert.Equal("UNAUTHENTICATED", (await Service().ExecuteAsync("provider-token", "Employer", default)).ErrorCode);
    }
    [Fact]
    public async Task MissingAndOversizedTokenAreRejectedWithoutProvider()
    {
        var service = Service();
        Assert.Equal("VALIDATION_FAILED", (await service.ExecuteAsync(null, "Candidate", default)).ErrorCode);
        Assert.Equal("VALIDATION_FAILED", (await service.ExecuteAsync(new string('a', 16385), "Candidate", default)).ErrorCode);
        verifier.VerifyNoOtherCalls();
    }
    [Fact]
    public async Task DisabledVerifierIsUnavailableWithoutCredentialsOrNetwork()
    {
        using var disabled = new FirebasePhoneVerifier(new FirebasePhoneOptions());
        Assert.Equal("PHONE_AUTH_UNAVAILABLE", (await disabled.VerifyAsync("synthetic", default)).ErrorCode);
    }
    [Fact]
    public void EnabledIncompleteConfigurationFailsClosed()
    {
        Assert.Throws<InvalidOperationException>(() => new FirebasePhoneOptions { Enabled = true }.Validate(false));
    }
    [Theory]
    [InlineData("phone", -60, true)]
    [InlineData("phone", -301, false)]
    [InlineData("phone", 61, false)]
    [InlineData("password", -1, false)]
    [InlineData("custom", -1, false)]
    public void VerifiedClaimPolicyRequiresRecentPhoneAuthentication(string provider, int age, bool accepted)
    {
        var now = DateTimeOffset.UtcNow;
        var claims = new Dictionary<string, object>
        {
            ["auth_time"] = now.ToUnixTimeSeconds() + age,
            ["phone_number"] = Phone,
            ["firebase"] = new Dictionary<string, object> { ["sign_in_provider"] = provider }
        };
        Assert.Equal(accepted, FirebasePhoneVerifier.ReadVerifiedClaims("provider-subject", claims, now) is not null);
        claims.Remove("phone_number");
        Assert.Null(FirebasePhoneVerifier.ReadVerifiedClaims("provider-subject", claims, now));
    }
    [Fact]
    public void FirebaseTenantClaimsCannotEnterTheDefaultProjectAccountSpace()
    {
        var now = DateTimeOffset.UtcNow;
        var claims = new Dictionary<string, object>
        {
            ["auth_time"] = now.ToUnixTimeSeconds(),
            ["phone_number"] = Phone,
            ["firebase"] = new Dictionary<string, object> { ["sign_in_provider"] = "phone", ["tenant"] = "another-tenant" }
        };
        Assert.Null(FirebasePhoneVerifier.ReadVerifiedClaims("provider-subject", claims, now));
    }
    [Fact]
    public void NonProductionRequiresRecipientsAndRejectsEmulatorConfiguration()
    {
        var file = Path.GetTempFileName();
        try
        {
            var options = new FirebasePhoneOptions
            {
                Enabled = true,
                ProjectId = "synthetic-project",
                ApiKey = "public-web-identifier",
                AppId = "public-app-identifier",
                AuthDomain = "synthetic-project.firebaseapp.com",
                CredentialsFile = file,
                RestrictRecipients = false
            };
            Assert.Throws<InvalidOperationException>(() => options.Validate(false));
            options.RestrictRecipients = true; options.AllowedPhoneSha256 = [new string('a', 64)];
            options.Validate(false);
            var previous = Environment.GetEnvironmentVariable("FIREBASE_AUTH_EMULATOR_HOST");
            try { Environment.SetEnvironmentVariable("FIREBASE_AUTH_EMULATOR_HOST", "local-test-emulator"); Assert.Throws<InvalidOperationException>(() => options.Validate(false)); }
            finally { Environment.SetEnvironmentVariable("FIREBASE_AUTH_EMULATOR_HOST", previous); }
        }
        finally { File.Delete(file); }
    }
}
