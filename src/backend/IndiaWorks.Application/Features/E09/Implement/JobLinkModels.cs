using System;

namespace IndiaWorks.Application.Features.E09.Implement;

public static class JobLinkErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string NotFound = "NOT_FOUND";
    public const string Inactive = "INACTIVE";
    public const string Expired = "EXPIRED";
    public const string InternalError = "INTERNAL_ERROR";
}

public sealed record CreateJobShareLinkRequest(
    Guid JobPostingId,
    string Channel,
    Guid? CandidateProfileId = null);

public sealed record CreateJobShareLinkResult(
    bool Success,
    Guid? ShareLinkId = null,
    string? ShareUrl = null,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static CreateJobShareLinkResult Ok(Guid shareLinkId, string shareUrl) =>
        new(true, shareLinkId, shareUrl);
    public static CreateJobShareLinkResult Fail(string code, string message) =>
        new(false, null, null, code, message);
}

public sealed record ResolvePublicJobResult(
    bool Success,
    Guid? JobPostingId = null,
    string? Title = null,
    string? Slug = null,
    string? Status = null,
    bool IsActive = false,
    string? CanonicalUrl = null,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static ResolvePublicJobResult Ok(
        Guid jobPostingId, string title, string? slug, string status, bool isActive, string canonicalUrl) =>
        new(true, jobPostingId, title, slug, status, isActive, canonicalUrl);

    public static ResolvePublicJobResult Fail(string code, string message) =>
        new(false, null, null, null, null, false, null, code, message);
}
