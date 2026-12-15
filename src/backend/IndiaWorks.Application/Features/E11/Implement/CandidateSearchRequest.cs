using System;
using System.Collections.Generic;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E11;

namespace IndiaWorks.Application.Features.E11.Implement;

/// <summary>
/// Request model for searching candidates.
/// </summary>
public sealed record CandidateSearchRequest(
    Guid OrganisationId,
    Guid UserAccountId,
    IReadOnlyCollection<Guid>? RoleIds = null,
    IReadOnlyCollection<Guid>? SpecialisationIds = null,
    IReadOnlyCollection<WorkMode>? WorkModes = null,
    IReadOnlyCollection<EngagementMode>? EngagementModes = null,
    string? City = null,
    string? State = null,
    Guid? GeographyId = null,
    int? MinExperienceMonths = null,
    int? MaxNoticePeriodDays = null,
    bool? VerifiedOnly = null,
    IReadOnlyCollection<string>? LanguageCodes = null,
    IReadOnlyCollection<Guid>? SkillIds = null,
    IReadOnlyCollection<Guid>? CredentialTypeIds = null,
    int First = 20,
    string? After = null,
    CandidateSearchSort Sort = CandidateSearchSort.Experience);