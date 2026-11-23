using System;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Domain.E11;

/// <summary>
/// Bridge table for candidate search skills facet index.
/// </summary>
public sealed class CandidateSearchSkillBridge
{
    public Guid Id { get; private set; }
    public Guid CandidateSearchProjectionId { get; private set; }
    public Guid SkillId { get; private set; }
    public string SkillName { get; private set; } = default!;

    // Navigation
    public CandidateSearchProjection? CandidateSearchProjection { get; private set; }

    private CandidateSearchSkillBridge() { }

    public static CandidateSearchSkillBridge Create(Guid candidateSearchProjectionId, Guid skillId, string skillName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(skillName);
        return new CandidateSearchSkillBridge
        {
            Id = Guid.NewGuid(),
            CandidateSearchProjectionId = candidateSearchProjectionId,
            SkillId = skillId,
            SkillName = skillName.Trim()
        };
    }
}

/// <summary>
/// Bridge table for candidate search language proficiencies facet index.
/// </summary>
public sealed class CandidateSearchLanguageBridge
{
    public Guid Id { get; private set; }
    public Guid CandidateSearchProjectionId { get; private set; }
    public string LanguageCode { get; private set; } = default!;
    public string LanguageName { get; private set; } = default!;
    public string? Proficiency { get; private set; }

    // Navigation
    public CandidateSearchProjection? CandidateSearchProjection { get; private set; }

    private CandidateSearchLanguageBridge() { }

    public static CandidateSearchLanguageBridge Create(
        Guid candidateSearchProjectionId,
        string languageCode,
        string languageName,
        string? proficiency = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(languageCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(languageName);
        return new CandidateSearchLanguageBridge
        {
            Id = Guid.NewGuid(),
            CandidateSearchProjectionId = candidateSearchProjectionId,
            LanguageCode = languageCode.Trim().ToLowerInvariant(),
            LanguageName = languageName.Trim(),
            Proficiency = proficiency?.Trim()
        };
    }
}

/// <summary>
/// Bridge table for candidate search credentials/certifications facet index.
/// </summary>
public sealed class CandidateSearchCredentialBridge
{
    public Guid Id { get; private set; }
    public Guid CandidateSearchProjectionId { get; private set; }
    public Guid CredentialTypeId { get; private set; }
    public string CredentialTypeName { get; private set; } = default!;
    public bool IsVerified { get; private set; }

    // Navigation
    public CandidateSearchProjection? CandidateSearchProjection { get; private set; }

    private CandidateSearchCredentialBridge() { }

    public static CandidateSearchCredentialBridge Create(
        Guid candidateSearchProjectionId,
        Guid credentialTypeId,
        string credentialTypeName,
        bool isVerified = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(credentialTypeName);
        return new CandidateSearchCredentialBridge
        {
            Id = Guid.NewGuid(),
            CandidateSearchProjectionId = candidateSearchProjectionId,
            CredentialTypeId = credentialTypeId,
            CredentialTypeName = credentialTypeName.Trim(),
            IsVerified = isVerified
        };
    }
}

/// <summary>
/// Bridge table for candidate search preferred geographies facet index.
/// </summary>
public sealed class CandidateSearchGeographyBridge
{
    public Guid Id { get; private set; }
    public Guid CandidateSearchProjectionId { get; private set; }
    public Guid GeographyId { get; private set; }
    public string City { get; private set; } = default!;
    public string State { get; private set; } = default!;
    public string? District { get; private set; }
    public string? Pincode { get; private set; }
    public decimal? Latitude { get; private set; }
    public decimal? Longitude { get; private set; }

    // Navigation
    public CandidateSearchProjection? CandidateSearchProjection { get; private set; }

    private CandidateSearchGeographyBridge() { }

    public static CandidateSearchGeographyBridge Create(
        Guid candidateSearchProjectionId,
        Guid geographyId,
        string city,
        string state,
        string? district = null,
        string? pincode = null,
        decimal? latitude = null,
        decimal? longitude = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(city);
        ArgumentException.ThrowIfNullOrWhiteSpace(state);
        return new CandidateSearchGeographyBridge
        {
            Id = Guid.NewGuid(),
            CandidateSearchProjectionId = candidateSearchProjectionId,
            GeographyId = geographyId,
            City = city.Trim(),
            State = state.Trim(),
            District = district?.Trim(),
            Pincode = pincode?.Trim(),
            Latitude = latitude,
            Longitude = longitude
        };
    }
}

/// <summary>
/// Bridge table for candidate search roles and specialisations facet index.
/// </summary>
public sealed class CandidateSearchRoleBridge
{
    public Guid Id { get; private set; }
    public Guid CandidateSearchProjectionId { get; private set; }
    public Guid RoleId { get; private set; }
    public string RoleName { get; private set; } = default!;
    public Guid? SpecialisationId { get; private set; }
    public string? SpecialisationName { get; private set; }
    public bool IsPrimary { get; private set; }

    // Navigation
    public CandidateSearchProjection? CandidateSearchProjection { get; private set; }

    private CandidateSearchRoleBridge() { }

    public static CandidateSearchRoleBridge Create(
        Guid candidateSearchProjectionId,
        Guid roleId,
        string roleName,
        Guid? specialisationId = null,
        string? specialisationName = null,
        bool isPrimary = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(roleName);
        return new CandidateSearchRoleBridge
        {
            Id = Guid.NewGuid(),
            CandidateSearchProjectionId = candidateSearchProjectionId,
            RoleId = roleId,
            RoleName = roleName.Trim(),
            SpecialisationId = specialisationId,
            SpecialisationName = specialisationName?.Trim(),
            IsPrimary = isPrimary
        };
    }
}

/// <summary>
/// Bridge table for candidate search work modes and engagement types facet index.
/// </summary>
public sealed class CandidateSearchWorkPreferenceBridge
{
    public Guid Id { get; private set; }
    public Guid CandidateSearchProjectionId { get; private set; }
    public WorkMode WorkMode { get; private set; }
    public EngagementMode EngagementMode { get; private set; }

    // Navigation
    public CandidateSearchProjection? CandidateSearchProjection { get; private set; }

    private CandidateSearchWorkPreferenceBridge() { }

    public static CandidateSearchWorkPreferenceBridge Create(
        Guid candidateSearchProjectionId,
        WorkMode workMode,
        EngagementMode engagementMode)
    {
        return new CandidateSearchWorkPreferenceBridge
        {
            Id = Guid.NewGuid(),
            CandidateSearchProjectionId = candidateSearchProjectionId,
            WorkMode = workMode,
            EngagementMode = engagementMode
        };
    }
}
