using System;
using System.Collections.Generic;
using HotChocolate;
using IndiaWorks.Domain.E08;

namespace IndiaWorks.Api.GraphQL.E08.Types;

public sealed class ScreeningAnswerInput
{
    public string RequirementKey { get; set; } = string.Empty;
    public string? AnswerJson { get; set; }
    public string? EvaluationStatus { get; set; } = "Pass";
}

public sealed class PrepareJobApplicationInput
{
    public Guid CandidateProfileId { get; set; }
    public Guid JobPostingId { get; set; }
    public List<ScreeningAnswerInput>? ScreeningAnswers { get; set; }
}

public sealed class JobApplicationReadinessPayload
{
    public bool Success { get; set; }
    public bool IsReady { get; set; }
    public bool HasAlreadyApplied { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
    public IReadOnlyList<string> HardBlocks { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Warnings { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> MissingFields { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> RequiredJustInTimeFields { get; set; } = Array.Empty<string>();
    public string? JobTitle { get; set; }
    public Guid? OrganisationId { get; set; }
}

public sealed class ApplyToJobInput
{
    public Guid CandidateProfileId { get; set; }
    public Guid JobPostingId { get; set; }
    public ApplicationSource Source { get; set; } = ApplicationSource.JobFeed;
    public List<ScreeningAnswerInput>? ScreeningAnswers { get; set; }
    public string? CandidateSnapshotJson { get; set; }
    public string? JobSnapshotJson { get; set; }
}

public sealed class ApplyToJobPayload
{
    public bool Success { get; set; }
    public Guid? ApplicationId { get; set; }
    public string? Status { get; set; }
    public bool IsDuplicate { get; set; }
    public string? ErrorCode { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed class CandidateApplicationSummary
{
    public Guid Id { get; set; }
    public Guid JobPostingId { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime AppliedAt { get; set; }
    public DateTime LastStatusAt { get; set; }
    public string Source { get; set; } = string.Empty;
}

public sealed class CandidateApplicationsListPayload
{
    public IReadOnlyList<CandidateApplicationSummary> Items { get; set; } = Array.Empty<CandidateApplicationSummary>();
    public int TotalCount { get; set; }
    public int Skip { get; set; }
    public int Take { get; set; }
}

public sealed class ApplicationTimelineEventDto
{
    public Guid Id { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string ActorType { get; set; } = string.Empty;
    public Guid? ActorUserAccountId { get; set; }
    public DateTime OccurredAt { get; set; }
    public string? DetailsJson { get; set; }
}

public sealed class ApplicationRequirementAnswerDto
{
    public Guid Id { get; set; }
    public string RequirementType { get; set; } = string.Empty;
    public string RequirementKey { get; set; } = string.Empty;
    public string? AnswerJson { get; set; }
    public string EvaluationStatus { get; set; } = string.Empty;
}

public sealed class ApplicationDetailTimelinePayload
{
    public bool Found { get; set; }
    public Guid? ApplicationId { get; set; }
    public Guid? CandidateProfileId { get; set; }
    public Guid? JobPostingId { get; set; }
    public string? JobTitle { get; set; }
    public string? Status { get; set; }
    public DateTime? AppliedAt { get; set; }
    public DateTime? LastStatusAt { get; set; }
    public IReadOnlyList<ApplicationTimelineEventDto> Timeline { get; set; } = Array.Empty<ApplicationTimelineEventDto>();
    public IReadOnlyList<ApplicationRequirementAnswerDto> RequirementAnswers { get; set; } = Array.Empty<ApplicationRequirementAnswerDto>();
}
