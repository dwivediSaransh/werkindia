using System;
using System.Collections.Generic;
using IndiaWorks.Domain.E11;

namespace IndiaWorks.Application.Features.E11.Implement;

public sealed record JobCandidateMatchesRequest(
    Guid OrganisationId,
    Guid UserAccountId,
    Guid JobPostingId,
    int First = 20,
    string? After = null,
    CandidateSearchSort Sort = CandidateSearchSort.Experience);

public sealed record CandidateMatchExplanation(
    Guid CandidateProfileId,
    int MatchScore,
    bool ExperienceMet,
    bool LocationMet,
    IReadOnlyList<string> MatchedSkills,
    string Summary);

public sealed record MatchedCandidateItem(
    CandidateSearchReadModel Candidate,
    CandidateMatchExplanation MatchExplanation);

public sealed record JobCandidateMatchesPage(
    IReadOnlyList<MatchedCandidateItem> Items,
    int TotalCount,
    CandidateSearchPageInfo PageInfo,
    string JobTitle,
    CandidateSearchFilter AppliedFilter);

public sealed record JobCandidateMatchesResult(
    bool IsSuccess,
    JobCandidateMatchesPage? Page,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static JobCandidateMatchesResult Success(JobCandidateMatchesPage page) => new(true, page);
    public static JobCandidateMatchesResult Failure(string errorCode, string errorMessage) => new(false, null, errorCode, errorMessage);
}
