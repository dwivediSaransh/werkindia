using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace IndiaWorks.Infrastructure.Persistence.Seed;

public sealed class UatSeedPackDataset
{
    public string Schema { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public List<UatOrganisationSeed> Organisations { get; set; } = new();
    public List<UatSubscriptionPlanSeed> SubscriptionPlans { get; set; } = new();
    public List<UatTaxonomySeed> Taxonomy { get; set; } = new();
    public List<UatCandidateSeed> Candidates { get; set; } = new();
    public List<UatJobSeed> Jobs { get; set; } = new();
    public List<UatEdgeCaseSeed> EdgeCases { get; set; } = new();
}

public sealed class UatOrganisationSeed
{
    public Guid Id { get; set; }
    public string LegalName { get; set; } = string.Empty;
    public string TradeName { get; set; } = string.Empty;
    public string Industry { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
}

public sealed class UatSubscriptionPlanSeed
{
    public Guid PlanId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Interval { get; set; } = string.Empty;
    public string Currency { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int FreeUnlockLimit { get; set; }
}

public sealed class UatTaxonomySeed
{
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
}

public sealed class UatCandidateSeed
{
    public Guid CandidateId { get; set; }
    public string SyntheticName { get; set; } = string.Empty;
    public string SyntheticEmail { get; set; } = string.Empty;
    public string SyntheticPhone { get; set; } = string.Empty;
    public string PrimaryRole { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public int ExperienceYears { get; set; }
    public bool IsConsentActive { get; set; }
    public int UnlockedCount { get; set; }
}

public sealed class UatJobSeed
{
    public Guid JobPostingId { get; set; }
    public Guid OrganisationId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string RoleCode { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public decimal SalaryMin { get; set; }
    public decimal SalaryMax { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Urgency { get; set; } = string.Empty;
}

public sealed class UatEdgeCaseSeed
{
    public string CaseId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid? OrganisationId { get; set; }
    public Guid? CandidateId { get; set; }
    public Guid? BlockedOrganisationId { get; set; }
    public string ExpectedStatus { get; set; } = string.Empty;
}

/// <summary>
/// Service and parser for loading and validating the deterministic UAT demo seed pack.
/// Enforces synthetic anonymity rules: strictly zero production PII.
/// </summary>
public static class DeterministicUatDemoSeedPack
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly Regex AadhaarRegex = new(@"^\d{4}\s?\d{4}\s?\d{4}$", RegexOptions.Compiled);
    private static readonly Regex PanRegex = new(@"^[A-Z]{5}[0-9]{4}[A-Z]$", RegexOptions.Compiled);

    public static UatSeedPackDataset LoadFromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            throw new ArgumentException("Seed JSON payload cannot be null or empty.", nameof(json));
        }

        var dataset = JsonSerializer.Deserialize<UatSeedPackDataset>(json, JsonOptions);
        if (dataset == null)
        {
            throw new InvalidOperationException("Failed to deserialize UAT seed pack dataset.");
        }

        Validate(dataset);
        return dataset;
    }

    public static void Validate(UatSeedPackDataset dataset)
    {
        if (dataset.Organisations == null || dataset.Organisations.Count == 0)
            throw new InvalidOperationException("UAT seed pack must contain at least one organisation.");

        if (dataset.SubscriptionPlans == null || dataset.SubscriptionPlans.Count == 0)
            throw new InvalidOperationException("UAT seed pack must contain at least one subscription plan.");

        if (dataset.Taxonomy == null || dataset.Taxonomy.Count == 0)
            throw new InvalidOperationException("UAT seed pack must contain taxonomy definitions.");

        if (dataset.Candidates == null || dataset.Candidates.Count == 0)
            throw new InvalidOperationException("UAT seed pack must contain synthetic candidates.");

        if (dataset.Jobs == null || dataset.Jobs.Count == 0)
            throw new InvalidOperationException("UAT seed pack must contain demo jobs.");

        if (dataset.EdgeCases == null || dataset.EdgeCases.Count == 0)
            throw new InvalidOperationException("UAT seed pack must define boundary edge cases.");

        // Invariant: Verify zero production PII across all candidate data
        foreach (var c in dataset.Candidates)
        {
            if (AadhaarRegex.IsMatch(c.SyntheticName) || AadhaarRegex.IsMatch(c.SyntheticPhone))
            {
                throw new InvalidOperationException("Production PII violation: Aadhaar detected in candidate seed.");
            }

            if (PanRegex.IsMatch(c.SyntheticName))
            {
                throw new InvalidOperationException("Production PII violation: PAN detected in candidate seed.");
            }

            // Emails must use test or internal domains only
            if (!c.SyntheticEmail.EndsWith(".test", StringComparison.OrdinalIgnoreCase) &&
                !c.SyntheticEmail.EndsWith(".internal", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Production PII violation: Non-synthetic email domain '{c.SyntheticEmail}'.");
            }

            // Phone numbers must use fictitious series (+91-55555-*)
            if (!c.SyntheticPhone.StartsWith("+91-55555-", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Production PII violation: Non-fictitious phone format '{c.SyntheticPhone}'.");
            }
        }
    }
}
