using IndiaWorks.Application.Features.E08.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E07;
using IndiaWorks.Domain.E08;
using System;

namespace IndiaWorks.Application.Features.E12.Apply;

/// <summary>
/// Request to apply for a job with promotion boost consideration.
/// </summary>
public sealed record ApplyJobWithPromotionBoostRequest(
    Guid OrganisationId,
    Guid CallerUserId,
    Guid CandidateProfileId,
    Guid JobPostingId,
    Guid? PromotionProductId, // Optional: if we want to check a specific promotion product, otherwise we check any active promotion for the job and organisation
    IReadOnlyList<ScreeningAnswerSubmission>? ScreeningAnswers = null,
    string? IdempotencyKey = null,
    string? CandidateSnapshotJson = null,
    string? JobSnapshotJson = null,
    ApplicationSource? Source = null);

/// <summary>
/// Result of applying for a job with promotion boost consideration.
/// </summary>
public sealed record ApplyJobWithPromotionBoostResult(
    bool Success,
    ApplicationStatus? Status = null,
    Guid? ApplicationId = null,
    bool IsApplied = false,
    bool IsDuplicate = false,
    string? ErrorCode = null,
    string? ErrorMessage = null,
    // Eligibility and relevance information
    bool IsEligible = false,
    IReadOnlyList<string>? HardGateFailures = null,
    IReadOnlyList<string>? Warnings = null,
    IReadOnlyList<string>? MissingFields = null,
    IReadOnlyList<string>? RequiredJustInTimeFields = null,
    // Promotion boost information
    bool PromotionApplied = false,
    string? PromotionAppliedReason = null,
    double? PromotionBoostAmount = null,
    double? FinalRelevanceScore = null,
    // Job and organisation info for display
    string? JobTitle = null,
    Guid? OrganisationId = null);