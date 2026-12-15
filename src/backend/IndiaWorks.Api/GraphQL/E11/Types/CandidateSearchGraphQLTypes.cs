using System;
using System.Collections.Generic;
using IndiaWorks.Api.GraphQL.E10.Types;
using IndiaWorks.Domain.E11;

namespace IndiaWorks.Api.GraphQL.E11.Types;

public sealed record CandidateSearchInput(
    Guid? JobPostingId = null,
    IReadOnlyList<Guid>? RoleIds = null,
    IReadOnlyList<Guid>? SpecialisationIds = null,
    IReadOnlyList<string>? WorkModes = null,
    IReadOnlyList<string>? EngagementModes = null,
    string? City = null,
    string? State = null,
    Guid? GeographyId = null,
    int? MinExperienceMonths = null,
    int? MaxNoticePeriodDays = null,
    bool? VerifiedOnly = false,
    IReadOnlyList<string>? LanguageCodes = null,
    IReadOnlyList<Guid>? SkillIds = null,
    IReadOnlyList<Guid>? CredentialTypeIds = null,
    string? Sort = null,
    Guid? CallerUserAccountId = null);

public sealed record JobCandidateMatchesInput(
    Guid OrganisationId,
    Guid JobPostingId,
    int First = 20,
    string? After = null,
    CandidateSearchSort Sort = CandidateSearchSort.Experience);

public sealed record CandidateMatchExplanationGql(
    Guid CandidateProfileId,
    int MatchScore,
    bool ExperienceMet,
    bool LocationMet,
    IReadOnlyList<string> MatchedSkills,
    string Summary);

public sealed record JobCandidateMatchesItemGql(
    MaskedCandidateCard Candidate,
    CandidateMatchExplanationGql Explanation);

public sealed class MaskedCandidateCard
{
    public Guid Id { get; set; }
    public string? DisplayName { get; set; }
    public string? RoleName { get; set; }
    public string? SpecialisationName { get; set; }
    public int ExperienceMonths { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public IReadOnlyList<string> VerificationFlags { get; set; } = Array.Empty<string>();
    public bool IsSearchable { get; set; }
}

public sealed class CandidateSearchEdge
{
    public string Cursor { get; set; } = default!;
    public MaskedCandidateCard Node { get; set; } = default!;
}

public sealed class CandidateSearchConnection
{
    public IReadOnlyList<CandidateSearchEdge> Edges { get; set; } = Array.Empty<CandidateSearchEdge>();
    public PageInfoDto PageInfo { get; set; } = default!;
    public int TotalCount { get; set; }
}

public sealed class JobCandidateMatchesEdge
{
    public string Cursor { get; set; } = default!;
    public JobCandidateMatchesItemGql Node { get; set; } = default!;
}

public sealed class JobCandidateMatchesConnection
{
    public IReadOnlyList<JobCandidateMatchesEdge> Edges { get; set; } = Array.Empty<JobCandidateMatchesEdge>();
    public PageInfoDto PageInfo { get; set; } = default!;
    public int TotalCount { get; set; }
    public string JobTitle { get; set; } = default!;
}
