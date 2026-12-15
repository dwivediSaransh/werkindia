using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E10;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E10.Implement;

public sealed class JobApplicantsQueryService : IJobApplicantsQueryService
{
    private readonly IJobApplicantsQueryRepository _repository;
    private readonly ILogger<JobApplicantsQueryService> _logger;

    public JobApplicantsQueryService(
        IJobApplicantsQueryRepository repository,
        ILogger<JobApplicantsQueryService> logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<JobApplicantsQueryResult> QueryApplicantsAsync(
        JobApplicantsQueryRequest request,
        CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.OrganisationId == Guid.Empty)
        {
            return JobApplicantsQueryResult.Fail(
                JobApplicantsErrorCodes.ValidationFailed,
                "OrganisationId cannot be empty.");
        }

        if (request.JobPostingId == Guid.Empty)
        {
            return JobApplicantsQueryResult.Fail(
                JobApplicantsErrorCodes.ValidationFailed,
                "JobPostingId cannot be empty.");
        }

        // Verify that the job posting exists and belongs to the specified organisation (tenancy isolation)
        var jobPosting = await _repository.GetJobPostingAsync(request.JobPostingId, ct);

        if (jobPosting == null)
        {
            return JobApplicantsQueryResult.Fail(
                JobApplicantsErrorCodes.JobNotFound,
                $"Job posting '{request.JobPostingId}' was not found.");
        }

        if (jobPosting.OrganisationId != request.OrganisationId)
        {
            _logger.LogWarning(
                "Access denied for OrganisationId {OrganisationId} on JobPostingId {JobPostingId}.",
                request.OrganisationId,
                request.JobPostingId);

            return JobApplicantsQueryResult.Fail(
                JobApplicantsErrorCodes.Forbidden,
                "Job posting does not belong to the specified organisation.");
        }

        var pageSize = Math.Clamp(request.First, 1, 100);
        var skip = Math.Max(0, request.Skip);
        if (!string.IsNullOrWhiteSpace(request.After))
        {
            if (int.TryParse(request.After, out var parsedSkip))
            {
                skip = Math.Max(0, parsedSkip);
            }
            else
            {
                try
                {
                    var decoded = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(request.After));
                    if (int.TryParse(decoded, out var b64Skip))
                    {
                        skip = Math.Max(0, b64Skip);
                    }
                }
                catch
                {
                    // keep skip
                }
            }
        }

        var totalCount = await _repository.CountApplicationsByJobAsync(
            request.JobPostingId,
            request.Status,
            request.Stage,
            request.OrganisationId,
            ct);

        var applications = await _repository.GetApplicationsByJobAsync(
            request.JobPostingId,
            skip,
            pageSize + 1,
            request.Status,
            request.Stage,
            request.OrganisationId,
            ct);

        var hasNextPage = applications.Count > pageSize;
        var pagedApps = applications.Take(pageSize).ToList();

        if (pagedApps.Count == 0)
        {
            return JobApplicantsQueryResult.Success(
                Array.Empty<JobApplicantItemDto>(),
                totalCount,
                false,
                null);
        }

        var candidateProfileIds = pagedApps.Select(a => a.CandidateProfileId).Distinct().ToList();

        // 1. Fetch unlocks for this organisation and candidate profiles
        var unlockSet = await _repository.GetUnlockedCandidateIdsAsync(request.OrganisationId, candidateProfileIds, ct);

        // 2. Fetch existing CRM relationships for this organisation and candidates
        var relationships = await _repository.GetRelationshipsAsync(request.OrganisationId, candidateProfileIds, ct);

        // 3. For unlocked candidates only, load user account login identifiers (contact phone/email)
        var unlockedUserAccountIds = pagedApps
            .Where(a => unlockSet.Contains(a.CandidateProfileId) && a.CandidateProfile != null)
            .Select(a => a.CandidateProfile!.UserAccountId)
            .Distinct()
            .ToList();

        var userAccountMap = unlockedUserAccountIds.Count > 0
            ? await _repository.GetUserContactDetailsAsync(unlockedUserAccountIds, ct)
            : new Dictionary<Guid, (string? Phone, string? Email)>();

        // 4. Map to DTOs applying strict masking rules
        var items = new List<JobApplicantItemDto>(pagedApps.Count);
        foreach (var app in pagedApps)
        {
            var isUnlocked = unlockSet.Contains(app.CandidateProfileId);
            relationships.TryGetValue(app.CandidateProfileId, out var rel);

            string displayName;
            string? contactPhone = null;
            string? contactEmail = null;

            if (isUnlocked)
            {
                displayName = app.CandidateProfile?.DisplayName ?? $"Candidate {app.CandidateProfileId.ToString()[..8]}";
                if (app.CandidateProfile != null && userAccountMap.TryGetValue(app.CandidateProfile.UserAccountId, out var contact))
                {
                    contactPhone = contact.Phone;
                    contactEmail = contact.Email;
                }
            }
            else
            {
                // Masked: no raw contact info is revealed
                displayName = $"Candidate {app.CandidateProfileId.ToString()[..8]}";
            }

            var stage = rel?.Stage ?? RelationshipStage.New;
            var notesCount = rel?.Notes.Count ?? 0;
            var tags = rel?.TagAssignments
                .Where(t => t.Tag != null)
                .Select(t => t.Tag!.Name)
                .ToList() ?? new List<string>();

            var answers = app.RequirementAnswers
                .Select(ans => new ScreeningAnswerSummaryDto(
                    ans.RequirementKey,
                    ans.AnswerJson,
                    ans.EvaluationStatus.ToString()))
                .ToList();

            var candidateCard = new MaskedCandidateCardDto(
                CandidateProfileId: app.CandidateProfileId,
                DisplayName: displayName,
                AlreadyUnlocked: isUnlocked,
                ContactPhone: contactPhone,
                ContactEmail: contactEmail,
                RelationshipStage: stage,
                NotesCount: notesCount,
                Tags: tags);

            items.Add(new JobApplicantItemDto(
                ApplicationId: app.Id,
                JobPostingId: app.JobPostingId,
                AppliedAt: app.AppliedAt,
                Status: app.Status.ToString(),
                Candidate: candidateCard,
                RequirementAnswers: answers));
        }

        var endCursor = items.Count > 0 ? (skip + items.Count).ToString() : null;

        return JobApplicantsQueryResult.Success(items, totalCount, hasNextPage, endCursor);
    }
}
