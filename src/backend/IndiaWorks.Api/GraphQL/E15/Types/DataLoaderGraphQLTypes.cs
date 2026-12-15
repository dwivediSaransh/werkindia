using System;

namespace IndiaWorks.Api.GraphQL.E15.Types;

public sealed record OrganisationDataLoaderPayload(
    Guid Id,
    string LegalName,
    string? TradeName,
    string? Sector,
    string VerificationStatus);

public sealed record JobPostingDataLoaderPayload(
    Guid Id,
    Guid OrganisationId,
    string Title,
    string Description,
    string EngagementMode,
    int? VacancyCount,
    string Status,
    DateTime? PostedAt);

public sealed record CandidateProfileDataLoaderPayload(
    Guid Id,
    string? DisplayName,
    string ProfileStatus,
    string VisibilityStatus,
    string DiscoverabilityStatus);

public sealed record RoleDataLoaderPayload(
    long Id,
    string CanonicalName,
    string Slug,
    long JobFamilyId,
    bool IsActive);

public sealed record SkillDataLoaderPayload(
    long Id,
    string Code,
    string Name,
    bool IsActive);

public sealed record GeographyDataLoaderPayload(
    Guid Id,
    string Type,
    string? Code,
    string Name);
