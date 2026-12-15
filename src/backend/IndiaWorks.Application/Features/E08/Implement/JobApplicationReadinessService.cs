using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Application.Features.E08.Implement;

public sealed class JobApplicationReadinessService : IJobApplicationReadinessService
{
    private readonly ICandidateApplicationRepository _applicationRepository;
    private readonly IJobPostingRepository _jobPostingRepository;
    private readonly ICandidateProfileRepository _candidateProfileRepository;
    private readonly CandidateJobEligibilityService _eligibilityService;

    public JobApplicationReadinessService(
        ICandidateApplicationRepository applicationRepository,
        IJobPostingRepository jobPostingRepository,
        ICandidateProfileRepository candidateProfileRepository,
        CandidateJobEligibilityService eligibilityService)
    {
        _applicationRepository = applicationRepository ?? throw new ArgumentNullException(nameof(applicationRepository));
        _jobPostingRepository = jobPostingRepository ?? throw new ArgumentNullException(nameof(jobPostingRepository));
        _candidateProfileRepository = candidateProfileRepository ?? throw new ArgumentNullException(nameof(candidateProfileRepository));
        _eligibilityService = eligibilityService ?? throw new ArgumentNullException(nameof(eligibilityService));
    }

    public async Task<JobApplicationReadinessResult> PrepareAsync(
        PrepareJobApplicationRequest request,
        CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));

        if (request.CandidateProfileId == Guid.Empty || request.JobPostingId == Guid.Empty)
        {
            return JobApplicationReadinessResult.Blocked(
                ApplicationErrorCodes.ValidationFailed,
                "CandidateProfileId and JobPostingId cannot be empty.",
                new[] { "Invalid identifier provided." },
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>());
        }

        // 1. Check if job exists and is open
        var job = await _jobPostingRepository.GetByIdAsync(request.JobPostingId, ct);
        if (job == null)
        {
            return JobApplicationReadinessResult.Blocked(
                ApplicationErrorCodes.JobNotFound,
                $"Job posting not found for ID: {request.JobPostingId}",
                new[] { "Job posting not found." },
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>());
        }

        if (job.Status != DraftStatus.Published || (job.ExpiresAt.HasValue && job.ExpiresAt.Value <= DateTime.UtcNow))
        {
            return JobApplicationReadinessResult.Blocked(
                ApplicationErrorCodes.JobNotOpen,
                "Job posting is not open for applications.",
                new[] { "Job is not published or has expired." },
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>(),
                hasAlreadyApplied: false,
                job.Title,
                job.OrganisationId);
        }

        // 2. Check if candidate has already applied
        var hasApplied = await _applicationRepository.HasAppliedAsync(request.CandidateProfileId, request.JobPostingId, ct);
        if (hasApplied)
        {
            return JobApplicationReadinessResult.AlreadyAppliedResult(job.Title, job.OrganisationId);
        }

        // 3. Check candidate exists
        var candidate = await _candidateProfileRepository.GetByIdAsync(request.CandidateProfileId, ct);
        if (candidate == null)
        {
            return JobApplicationReadinessResult.Blocked(
                ApplicationErrorCodes.CandidateNotFound,
                $"Candidate profile not found for ID: {request.CandidateProfileId}",
                new[] { "Candidate profile not found." },
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>(),
                hasAlreadyApplied: false,
                job.Title,
                job.OrganisationId);
        }

        // 4. Evaluate qualifications via CandidateJobEligibilityService
        var eligibility = await _eligibilityService.EvaluateAsync(
            new CandidateJobEligibilityRequest(request.CandidateProfileId, request.JobPostingId), ct);

        var hardBlocks = new List<string>(eligibility.HardGateFailures);
        var warnings = new List<string>(eligibility.Warnings);
        var missingFields = new List<string>(eligibility.MissingFields);
        var requiredJustInTimeFields = new List<string>();

        // 5. Evaluate screening questions
        if (job.JobScreeningQuestions != null)
        {
            foreach (var q in job.JobScreeningQuestions)
            {
                requiredJustInTimeFields.Add($"question:{q.Id}:{q.QuestionText}");

                var answered = request.ScreeningAnswers?.Any(a => a.RequirementKey == q.Id.ToString()) ?? false;
                if (!answered)
                {
                    missingFields.Add($"Screening question unanswered: {q.QuestionText}");
                }
            }
        }

        if (hardBlocks.Count > 0)
        {
            return JobApplicationReadinessResult.Blocked(
                ApplicationErrorCodes.HardRequirementMissing,
                "Candidate lacks one or more required qualifications for this job.",
                hardBlocks,
                warnings,
                missingFields,
                requiredJustInTimeFields,
                hasAlreadyApplied: false,
                job.Title,
                job.OrganisationId);
        }

        return JobApplicationReadinessResult.Ready(
            warnings,
            missingFields,
            requiredJustInTimeFields,
            job.Title,
            job.OrganisationId);
    }
}
