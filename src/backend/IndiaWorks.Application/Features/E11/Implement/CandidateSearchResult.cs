using System;
using IndiaWorks.Domain.E11;

namespace IndiaWorks.Application.Features.E11.Implement;

/// <summary>
/// Result of searching candidates.
/// </summary>
public sealed record CandidateSearchResult(
    bool IsSuccess,
    CandidateSearchResultPage? Page,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static CandidateSearchResult Success(CandidateSearchResultPage page) =>
        new(true, page);

    public static CandidateSearchResult Failure(string errorCode, string errorMessage) =>
        new(false, null, errorCode, errorMessage);
}