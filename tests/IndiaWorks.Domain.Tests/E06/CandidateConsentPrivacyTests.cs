using IndiaWorks.Domain.E06;
using Xunit;

namespace IndiaWorks.Domain.Tests.E06;

/// <summary>
/// IW8-120 guards: the consent/discoverability entities must not introduce any secret, contact or
/// identity value, and the story must not add logging or a search projection that could emit one.
/// Both checks are source-level so they fail if such a member is added later.
/// </summary>
public sealed class CandidateConsentPrivacyTests
{
    private static readonly string[] ForbiddenTokens =
    [
        "otp",
        "token",
        "aadhaar",
        "pan",
        "passport",
        "phone",
        "mobile",
        "email",
        "contactnumber",
        "password",
        "secret",
        "iban",
        "creditcard",
        "cvv"
    ];

    [Fact]
    public void ConsentAndDiscoverabilityEntities_ExposeNoSecretContactOrIdentityMembers()
    {
        foreach (var type in new[]
                 {
                     typeof(CandidateConsent),
                     typeof(CandidateConsentPurpose),
                     typeof(CandidateConsentStatus),
                     typeof(CandidateDiscoverability)
                 })
        {
            var members = type.GetProperties().Select(p => p.Name)
                .Concat(type.GetMethods().Where(m => m.DeclaringType == type).Select(m => m.Name))
                .Concat(type.GetFields(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Select(f => f.Name));

            foreach (var member in members)
            {
                foreach (var forbidden in ForbiddenTokens)
                {
                    Assert.DoesNotContain(forbidden, member, StringComparison.OrdinalIgnoreCase);
                }
            }
        }
    }

    [Fact]
    public void ConsentAndDiscoverabilitySources_ContainNoSensitiveDataOrLogging()
    {
        var root = FindRepositoryRoot();
        var sources = new[]
        {
            Path.Combine(root, "src", "backend", "IndiaWorks.Domain", "E06", "CandidateConsent.cs"),
            Path.Combine(root, "src", "backend", "IndiaWorks.Domain", "E06", "CandidateConsentPurpose.cs"),
            Path.Combine(root, "src", "backend", "IndiaWorks.Domain", "E06", "CandidateConsentStatus.cs"),
            Path.Combine(root, "src", "backend", "IndiaWorks.Domain", "E06", "CandidateDiscoverability.cs"),
            Path.Combine(root, "src", "backend", "IndiaWorks.Infrastructure", "Persistence", "Configurations", "E06",
                "CandidateConsentConfiguration.cs")
        };

        foreach (var source in sources)
        {
            Assert.True(File.Exists(source), $"Expected story source '{source}' to exist.");
            var content = File.ReadAllText(source);

            Assert.DoesNotContain("ILogger", content, StringComparison.Ordinal);
            Assert.DoesNotContain("Console.Write", content, StringComparison.Ordinal);
            Assert.DoesNotContain("LogInformation", content, StringComparison.Ordinal);
            Assert.DoesNotContain("LogError", content, StringComparison.Ordinal);
            Assert.DoesNotContain("LogDebug", content, StringComparison.Ordinal);

            foreach (var forbidden in new[] { "Aadhaar", "PAN", "OTP", "RefreshToken", "Password", "PhoneNumber", "EmailAddress" })
            {
                Assert.DoesNotContain(forbidden, content, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public void DiscoverabilityPrivacySource_ContainsNoRawContactOrIdentityProjection()
    {
        var root = FindRepositoryRoot();
        var profileSource = File.ReadAllText(
            Path.Combine(root, "src", "backend", "IndiaWorks.Domain", "E06", "CandidateProfile.cs"));
        var configurationSource = File.ReadAllText(
            Path.Combine(root, "src", "backend", "IndiaWorks.Infrastructure", "Persistence", "Configurations", "E06",
                "CandidateProfileConfiguration.cs"));

        foreach (var content in new[] { profileSource, configurationSource })
        {
            foreach (var forbidden in new[] { "Aadhaar", "PAN", "OTP", "RefreshToken", "Password", "PhoneNumber", "EmailAddress" })
            {
                Assert.DoesNotContain(forbidden, content, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "IndiaWorks.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate IndiaWorks.slnx from test output directory.");
    }
}
