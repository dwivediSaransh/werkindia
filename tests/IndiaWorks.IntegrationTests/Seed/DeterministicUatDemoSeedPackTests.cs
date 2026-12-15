using System;
using System.IO;
using System.Linq;
using IndiaWorks.Infrastructure.Persistence.Seed;
using Xunit;

namespace IndiaWorks.IntegrationTests.Seed;

/// <summary>
/// IW8-275: Deterministic UAT/Demo Seed Pack Tests.
/// Validates synthetic data generation, complete domain coverage, boundary edge cases,
/// and strict production PII exclusion invariants.
/// </summary>
public sealed class DeterministicUatDemoSeedPackTests
{
    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir != null && !File.Exists(System.IO.Path.Combine(dir.FullName, "IndiaWorks.slnx")))
        {
            dir = dir.Parent;
        }
        return dir?.FullName ?? AppContext.BaseDirectory;
    }

    [Fact]
    public void LoadDeterministicUatDemoSeedPack_FromFile_SucceedsWithAllDomains()
    {
        var repoRoot = FindRepoRoot();
        var jsonPath = System.IO.Path.Combine(
            repoRoot,
            "src",
            "backend",
            "IndiaWorks.Infrastructure",
            "Persistence",
            "Seed",
            "create-deterministic-uat-demo-seed-pack.json");

        Assert.True(File.Exists(jsonPath), $"Seed pack JSON file not found at {jsonPath}");

        var json = File.ReadAllText(jsonPath);
        var dataset = DeterministicUatDemoSeedPack.LoadFromJson(json);

        Assert.NotNull(dataset);
        Assert.NotEmpty(dataset.Organisations);
        Assert.NotEmpty(dataset.SubscriptionPlans);
        Assert.NotEmpty(dataset.Taxonomy);
        Assert.NotEmpty(dataset.Candidates);
        Assert.NotEmpty(dataset.Jobs);
        Assert.NotEmpty(dataset.EdgeCases);

        // Verify Organisations
        var verifiedOrg = dataset.Organisations.FirstOrDefault(o => o.IsVerified);
        Assert.NotNull(verifiedOrg);
        Assert.False(string.IsNullOrWhiteSpace(verifiedOrg.LegalName));

        // Verify Plans
        Assert.Contains(dataset.SubscriptionPlans, p => p.Code == "FREE_EVALUATION" && p.FreeUnlockLimit == 5);
        Assert.Contains(dataset.SubscriptionPlans, p => p.Code == "GROWTH_MONTHLY" && p.Amount > 0);

        // Verify Taxonomy
        Assert.Contains(dataset.Taxonomy, t => t.Roles.Count > 0);

        // Verify Candidates have synthetic emails and phones
        foreach (var candidate in dataset.Candidates)
        {
            Assert.EndsWith(".test", candidate.SyntheticEmail);
            Assert.StartsWith("+91-55555-", candidate.SyntheticPhone);
        }
    }

    [Fact]
    public void SeedPack_RejectsProductionPii_WhenEmailIsRealDomain()
    {
        var dataset = new UatSeedPackDataset
        {
            Organisations = new() { new UatOrganisationSeed { Id = Guid.NewGuid(), LegalName = "Test Org" } },
            SubscriptionPlans = new() { new UatSubscriptionPlanSeed { PlanId = Guid.NewGuid(), Code = "FREE" } },
            Taxonomy = new() { new UatTaxonomySeed { Code = "TAX", Roles = new() { "Role1" } } },
            Candidates = new()
            {
                new UatCandidateSeed
                {
                    CandidateId = Guid.NewGuid(),
                    SyntheticName = "Real Candidate",
                    SyntheticEmail = "candidate.real@gmail.com", // Non-synthetic domain
                    SyntheticPhone = "+91-55555-00001"
                }
            },
            Jobs = new() { new UatJobSeed { JobPostingId = Guid.NewGuid(), Title = "Demo Job" } },
            EdgeCases = new() { new UatEdgeCaseSeed { CaseId = "EDGE-01", ExpectedStatus = "PAYWALL_REQUIRED" } }
        };

        var ex = Assert.Throws<InvalidOperationException>(() =>
            DeterministicUatDemoSeedPack.Validate(dataset));

        Assert.Contains("Non-synthetic email domain", ex.Message);
    }

    [Fact]
    public void SeedPack_RejectsProductionPii_WhenPhoneIsRealSeries()
    {
        var dataset = new UatSeedPackDataset
        {
            Organisations = new() { new UatOrganisationSeed { Id = Guid.NewGuid(), LegalName = "Test Org" } },
            SubscriptionPlans = new() { new UatSubscriptionPlanSeed { PlanId = Guid.NewGuid(), Code = "FREE" } },
            Taxonomy = new() { new UatTaxonomySeed { Code = "TAX", Roles = new() { "Role1" } } },
            Candidates = new()
            {
                new UatCandidateSeed
                {
                    CandidateId = Guid.NewGuid(),
                    SyntheticName = "Real Candidate",
                    SyntheticEmail = "candidate.real@indiaworks.test",
                    SyntheticPhone = "+919876543210" // Non-fictitious phone
                }
            },
            Jobs = new() { new UatJobSeed { JobPostingId = Guid.NewGuid(), Title = "Demo Job" } },
            EdgeCases = new() { new UatEdgeCaseSeed { CaseId = "EDGE-01", ExpectedStatus = "PAYWALL_REQUIRED" } }
        };

        var ex = Assert.Throws<InvalidOperationException>(() =>
            DeterministicUatDemoSeedPack.Validate(dataset));

        Assert.Contains("Non-fictitious phone format", ex.Message);
    }

    [Fact]
    public void SeedPack_EdgeCases_CoverRequiredScenarios()
    {
        var repoRoot = FindRepoRoot();
        var jsonPath = System.IO.Path.Combine(
            repoRoot,
            "src",
            "backend",
            "IndiaWorks.Infrastructure",
            "Persistence",
            "Seed",
            "create-deterministic-uat-demo-seed-pack.json");

        var json = File.ReadAllText(jsonPath);
        var dataset = DeterministicUatDemoSeedPack.LoadFromJson(json);

        // Edge case 1: Paywall boundary
        var paywallCase = dataset.EdgeCases.FirstOrDefault(e => e.ExpectedStatus == "PAYWALL_REQUIRED");
        Assert.NotNull(paywallCase);
        Assert.NotNull(paywallCase.OrganisationId);

        // Edge case 2: Withdrawn consent
        var consentCase = dataset.EdgeCases.FirstOrDefault(e => e.ExpectedStatus == "DISCOVERY_SUPPRESSED");
        Assert.NotNull(consentCase);
        Assert.NotNull(consentCase.CandidateId);

        // Edge case 3: Forbidden candidate block
        var blockCase = dataset.EdgeCases.FirstOrDefault(e => e.ExpectedStatus == "FORBIDDEN");
        Assert.NotNull(blockCase);
        Assert.NotNull(blockCase.CandidateId);
        Assert.NotNull(blockCase.BlockedOrganisationId);
    }

    [Fact]
    public void SeedPack_Validation_ThrowsOnEmptyOrNullJson()
    {
        Assert.Throws<ArgumentException>(() =>
            DeterministicUatDemoSeedPack.LoadFromJson("   "));
    }
}
