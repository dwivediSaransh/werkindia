using System;
using System.Collections.Generic;

namespace IndiaWorks.Api.GraphQL.E09.Types;

public sealed class SaveJobInput
{
    public Guid CandidateProfileId { get; set; }
    public Guid JobPostingId { get; set; }
}

public sealed class SaveJobPayload
{
    public bool Success { get; set; }
    public bool AlreadySaved { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed class UnsaveJobInput
{
    public Guid CandidateProfileId { get; set; }
    public Guid JobPostingId { get; set; }
}

public sealed class UnsaveJobPayload
{
    public bool Success { get; set; }
    public bool WasSaved { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed class SavedJobItemType
{
    public Guid CandidateProfileId { get; set; }
    public Guid JobPostingId { get; set; }
    public DateTime SavedAt { get; set; }
}

public sealed class SavedJobsConnection
{
    public IReadOnlyList<SavedJobItemType> Items { get; set; } = Array.Empty<SavedJobItemType>();
    public int TotalCount { get; set; }
    public string? NextCursor { get; set; }
    public bool HasNextPage => !string.IsNullOrEmpty(NextCursor);
}

public sealed class CreateJobShareLinkInput
{
    public Guid JobPostingId { get; set; }
    public string Channel { get; set; } = default!;
    public Guid? CandidateProfileId { get; set; }
}

public sealed class CreateJobShareLinkPayload
{
    public bool Success { get; set; }
    public Guid? ShareLinkId { get; set; }
    public string? ShareUrl { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed class PublicJobPayload
{
    public bool Success { get; set; }
    public Guid? JobPostingId { get; set; }
    public string? Title { get; set; }
    public string? Slug { get; set; }
    public string? Status { get; set; }
    public bool IsActive { get; set; }
    public string? CanonicalUrl { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
}

