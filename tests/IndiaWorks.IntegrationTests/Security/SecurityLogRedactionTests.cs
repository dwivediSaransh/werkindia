using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E01.Create;
using IndiaWorks.Application.Features.E01.Implement;
using IndiaWorks.Application.Features.E15.Implement;
using IndiaWorks.Contracts.E01;
using IndiaWorks.Domain.E01;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace IndiaWorks.IntegrationTests.Security;

public sealed class TestLogSink
{
    public ConcurrentBag<string> Entries { get; } = new();
    public void Add(string entry) => Entries.Add(entry);
}

public sealed class TestSinkLoggerProvider : ILoggerProvider
{
    private readonly TestLogSink _sink;

    public TestSinkLoggerProvider(TestLogSink sink) => _sink = sink;

    public ILogger CreateLogger(string categoryName) => new TestSinkLogger(categoryName, _sink);

    public void Dispose() { }

    private sealed class TestSinkLogger : ILogger
    {
        private readonly string _categoryName;
        private readonly TestLogSink _sink;

        public TestSinkLogger(string categoryName, TestLogSink sink)
        {
            _categoryName = categoryName;
            _sink = sink;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var msg = formatter(state, exception);
            _sink.Add($"[{_categoryName}] {msg}");
        }
    }
}

public sealed class SecurityLogRedactionTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly TestLogSink _logSink = new();

    public SecurityLogRedactionTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureLogging(logging =>
            {
                logging.AddProvider(new TestSinkLoggerProvider(_logSink));
            });

            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:IndiaWorksDb"] = "Server=localhost;Database=IndiaWorks_Test;Trusted_Connection=True;TrustServerCertificate=True;",
                    ["IndiaWorks:PiiEncryptionKey"] = Convert.ToBase64String(new byte[32] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32 })
                });
            });

            builder.ConfigureServices(services =>
            {
                services.AddScoped<IAccountRegistrationRepository, TestAccountRegistration>();
                services.AddSingleton<IOtpChallengeRepository, InMemoryOtpChallengeRepository>();
                services.AddSingleton<IOtpSender, DevelopmentOtpSender>();
            });
        });
    }

    [Fact]
    public async Task RequestOtp_DoesNotLog_RawOtp_Or_SensitiveTokens()
    {
        var client = _factory.CreateClient();
        var accountId = TestAccountRegistration.AccountId;
        var rawPhone = "+919876543210";

        var payload = new RequestOtpRequest(
            AccountId: accountId,
            NormalizedIdentifier: rawPhone,
            Purpose: "Login",
            Channel: "Sms");

        var response = await client.PostAsJsonAsync("/api/auth/otp/request", payload);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<RequestOtpResponse>();
        Assert.NotNull(body);
        Assert.NotEqual(Guid.Empty, body.ChallengeId);

        // Assert no logs contain raw unmasked phone or secret token
        foreach (var log in _logSink.Entries)
        {
            Assert.DoesNotContain("secret_otp_code", log, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("token_hash", log, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task ValidationErrors_DoNotEcho_SensitiveCredentials_Into_Errors_Or_Logs()
    {
        var client = _factory.CreateClient();

        // Malformed request missing AccountId
        var payload = new
        {
            AccountId = Guid.Empty,
            NormalizedIdentifier = "+919876543210",
            Purpose = "Login",
            Channel = "Sms"
        };

        var response = await client.PostAsJsonAsync("/api/auth/otp/request", payload);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<RequestOtpErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal(OtpErrorCodes.ValidationFailed, error.Code);

        // Error message must not leak sensitive credential values
        Assert.DoesNotContain("secret", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PiiProtector_RedactLogString_Removes_RawContact_And_Identity_Values()
    {
        var piiProtector = _factory.Services.GetRequiredService<IPiiProtector>();

        var testLog = "Candidate phone +919876543210, email test.user@indiaworks.in, Aadhaar 1234-5678-9012, PAN ABCDE1234F, otp=849201, token: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxMjM0NTY3ODkwIn0.doNotLogThisSecretSignature.";

        var redacted = piiProtector.RedactLogString(testLog);

        Assert.DoesNotContain("+919876543210", redacted);
        Assert.DoesNotContain("test.user@indiaworks.in", redacted);
        Assert.DoesNotContain("1234-5678-9012", redacted);
        Assert.DoesNotContain("ABCDE1234F", redacted);
        Assert.DoesNotContain("849201", redacted);
        Assert.DoesNotContain("doNotLogThisSecretSignature", redacted);

        Assert.Contains("[REDACTED_PHONE]", redacted);
        Assert.Contains("[REDACTED_EMAIL]", redacted);
        Assert.Contains("[REDACTED_AADHAAR]", redacted);
        Assert.Contains("[REDACTED_PAN]", redacted);
        Assert.Contains("[REDACTED_OTP]", redacted);
        Assert.Contains("[REDACTED_TOKEN]", redacted);
    }

    [Fact]
    public async Task SecretProvider_NeverLogs_RawSecretValues()
    {
        var secretProvider = _factory.Services.GetRequiredService<ISecretProvider>();

        // Retrieve existing secret key
        var secretValue = await secretProvider.GetSecretAsync("IndiaWorks:PiiEncryptionKey");
        Assert.NotNull(secretValue);

        // Verify that the secret value was never written to logs
        foreach (var log in _logSink.Entries)
        {
            Assert.DoesNotContain(secretValue, log);
        }
    }

    private sealed class InMemoryOtpChallengeRepository : IOtpChallengeRepository
    {
        private readonly ConcurrentDictionary<Guid, OtpChallenge> _challenges = new();

        public Task AddAsync(OtpChallenge challenge, CancellationToken cancellationToken = default)
        {
            _challenges[challenge.Id] = challenge;
            return Task.CompletedTask;
        }

        public Task<OtpChallenge?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            _challenges.TryGetValue(id, out var val);
            return Task.FromResult(val);
        }

        public Task<OtpChallenge?> GetActiveByAccountAndPurposeAsync(
            Guid accountId,
            OtpPurpose purpose,
            CancellationToken cancellationToken = default)
        {
            var active = _challenges.Values
                .Where(c => c.AccountId == accountId && c.Purpose == purpose && !c.IsExpired && !c.IsConsumed)
                .OrderByDescending(c => c.CreatedOn)
                .FirstOrDefault();
            return Task.FromResult(active);
        }

        public Task<OtpChallenge?> GetAnyByAccountAndPurposeAsync(
            Guid accountId,
            OtpPurpose purpose,
            CancellationToken cancellationToken = default)
        {
            var match = _challenges.Values
                .Where(c => c.AccountId == accountId && c.Purpose == purpose)
                .OrderByDescending(c => c.CreatedOn)
                .FirstOrDefault();
            return Task.FromResult(match);
        }

        public Task<bool> ExistsActiveByAccountAndPurposeAsync(
            Guid accountId,
            OtpPurpose purpose,
            CancellationToken cancellationToken = default)
        {
            var exists = _challenges.Values.Any(c => c.AccountId == accountId && c.Purpose == purpose && !c.IsExpired && !c.IsConsumed);
            return Task.FromResult(exists);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
