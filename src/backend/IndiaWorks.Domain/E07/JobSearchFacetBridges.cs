using System;

namespace IndiaWorks.Domain.E07;

/// <summary>
/// Projection bridge for skills required or preferred by a published job posting.
/// </summary>
public sealed class JobSearchSkillBridge
{
    public Guid Id { get; private set; }
    public Guid JobSearchProjectionId { get; private set; }
    public Guid SkillId { get; private set; }
    public string SkillName { get; private set; } = default!;
    public bool IsRequired { get; private set; }

    // Navigation
    public JobSearchProjection? JobSearchProjection { get; private set; }

    private JobSearchSkillBridge() { }

    public static JobSearchSkillBridge Create(Guid jobSearchProjectionId, Guid skillId, string skillName, bool isRequired = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(skillName);
        return new JobSearchSkillBridge
        {
            Id = Guid.NewGuid(),
            JobSearchProjectionId = jobSearchProjectionId,
            SkillId = skillId,
            SkillName = skillName.Trim(),
            IsRequired = isRequired
        };
    }
}

/// <summary>
/// Projection bridge for language requirements of a published job posting.
/// </summary>
public sealed class JobSearchLanguageBridge
{
    public Guid Id { get; private set; }
    public Guid JobSearchProjectionId { get; private set; }
    public string LanguageCode { get; private set; } = default!;
    public string LanguageName { get; private set; } = default!;
    public string? MinProficiency { get; private set; }
    public bool IsRequired { get; private set; }

    // Navigation
    public JobSearchProjection? JobSearchProjection { get; private set; }

    private JobSearchLanguageBridge() { }

    public static JobSearchLanguageBridge Create(
        Guid jobSearchProjectionId,
        string languageCode,
        string languageName,
        string? minProficiency = null,
        bool isRequired = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(languageName);
        return new JobSearchLanguageBridge
        {
            Id = Guid.NewGuid(),
            JobSearchProjectionId = jobSearchProjectionId,
            LanguageCode = languageCode.Trim().ToLowerInvariant(),
            LanguageName = languageName.Trim(),
            MinProficiency = minProficiency?.Trim(),
            IsRequired = isRequired
        };
    }
}

/// <summary>
/// Projection bridge for credentials/certifications required by a published job posting.
/// </summary>
public sealed class JobSearchCredentialBridge
{
    public Guid Id { get; private set; }
    public Guid JobSearchProjectionId { get; private set; }
    public Guid CredentialTypeId { get; private set; }
    public string CredentialTypeName { get; private set; } = default!;
    public bool IsRequired { get; private set; }

    // Navigation
    public JobSearchProjection? JobSearchProjection { get; private set; }

    private JobSearchCredentialBridge() { }

    public static JobSearchCredentialBridge Create(
        Guid jobSearchProjectionId,
        Guid credentialTypeId,
        string credentialTypeName,
        bool isRequired = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(credentialTypeName);
        return new JobSearchCredentialBridge
        {
            Id = Guid.NewGuid(),
            JobSearchProjectionId = jobSearchProjectionId,
            CredentialTypeId = credentialTypeId,
            CredentialTypeName = credentialTypeName.Trim(),
            IsRequired = isRequired
        };
    }
}

/// <summary>
/// Projection bridge for physical or digital assets required by a published job posting.
/// </summary>
public sealed class JobSearchAssetBridge
{
    public Guid Id { get; private set; }
    public Guid JobSearchProjectionId { get; private set; }
    public Guid AssetTypeId { get; private set; }
    public string AssetTypeName { get; private set; } = default!;
    public bool IsRequired { get; private set; }

    // Navigation
    public JobSearchProjection? JobSearchProjection { get; private set; }

    private JobSearchAssetBridge() { }

    public static JobSearchAssetBridge Create(
        Guid jobSearchProjectionId,
        Guid assetTypeId,
        string assetTypeName,
        bool isRequired = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(assetTypeName);
        return new JobSearchAssetBridge
        {
            Id = Guid.NewGuid(),
            JobSearchProjectionId = jobSearchProjectionId,
            AssetTypeId = assetTypeId,
            AssetTypeName = assetTypeName.Trim(),
            IsRequired = isRequired
        };
    }
}

/// <summary>
/// Projection bridge for benefits offered by a published job posting.
/// </summary>
public sealed class JobSearchBenefitBridge
{
    public Guid Id { get; private set; }
    public Guid JobSearchProjectionId { get; private set; }
    public Guid BenefitTypeId { get; private set; }
    public string BenefitCode { get; private set; } = default!;
    public string BenefitName { get; private set; } = default!;

    // Navigation
    public JobSearchProjection? JobSearchProjection { get; private set; }

    private JobSearchBenefitBridge() { }

    public static JobSearchBenefitBridge Create(Guid jobSearchProjectionId, Guid benefitTypeId, string benefitCode, string benefitName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(benefitCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(benefitName);
        return new JobSearchBenefitBridge
        {
            Id = Guid.NewGuid(),
            JobSearchProjectionId = jobSearchProjectionId,
            BenefitTypeId = benefitTypeId,
            BenefitCode = benefitCode.Trim().ToUpperInvariant(),
            BenefitName = benefitName.Trim()
        };
    }
}

/// <summary>
/// Projection bridge for additional work locations and geography tags of a published job posting.
/// </summary>
public sealed class JobSearchGeographyBridge
{
    public Guid Id { get; private set; }
    public Guid JobSearchProjectionId { get; private set; }
    public Guid GeographyId { get; private set; }
    public string City { get; private set; } = default!;
    public string State { get; private set; } = default!;
    public decimal? Latitude { get; private set; }
    public decimal? Longitude { get; private set; }
    public bool IsPrimary { get; private set; }

    // Navigation
    public JobSearchProjection? JobSearchProjection { get; private set; }

    private JobSearchGeographyBridge() { }

    public static JobSearchGeographyBridge Create(
        Guid jobSearchProjectionId,
        Guid geographyId,
        string city,
        string state,
        decimal? latitude = null,
        decimal? longitude = null,
        bool isPrimary = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(city);
        ArgumentException.ThrowIfNullOrWhiteSpace(state);
        return new JobSearchGeographyBridge
        {
            Id = Guid.NewGuid(),
            JobSearchProjectionId = jobSearchProjectionId,
            GeographyId = geographyId,
            City = city.Trim(),
            State = state.Trim(),
            Latitude = latitude,
            Longitude = longitude,
            IsPrimary = isPrimary
        };
    }
}
