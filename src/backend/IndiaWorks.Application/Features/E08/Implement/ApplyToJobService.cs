using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Application.Features.E07.Implement;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E08;

namespace IndiaWorks.Application.Features.E08.Implement;

public sealed class ApplyToJobService : IApplyToJobService
{
    private readonly ICandidateApplicationRepository _applicationRepository;
    private readonly IJobApplicationReadinessService _readinessService;
    private readonly IJobPostingRepository _jobPostingRepository;
    private readonly ICandidateProfileRepository _candidateProfileRepository;

    public ApplyToJobService(
        ICandidateApplicationRepository applicationRepository,
        IJobApplicationReadinessService readinessService,
        IJobPostingRepository jobPostingRepository,
        ICandidateProfileRepository candidateProfileRepository)
    {
        _applicationRepository = applicationRepository ?? throw new ArgumentNullException(nameof(applicationRepository));
        _readinessService = readinessService ?? throw new ArgumentNullException(nameof(readinessService));
        _jobPostingRepository = jobPostingRepository ?? throw new ArgumentNullException(nameof(jobPostingRepository));
        _candidateProfileRepository = candidateProfileRepository ?? throw new ArgumentNullException(nameof(candidateProfileRepository));
    }

    public async Task<ApplyToJobResult> ApplyAsync(ApplyToJobRequest request, CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));

        if (request.CandidateProfileId == Guid.Empty || request.JobPostingId == Guid.Empty)
        {
            return ApplyToJobResult.Fail(ApplicationErrorCodes.ValidationFailed, "CandidateProfileId and JobPostingId cannot be empty.");
        }

        // 1. Idempotency check: see if already applied
        var existing = await _applicationRepository.GetByCandidateAndJobAsync(request.CandidateProfileId, request.JobPostingId, ct);
        if (existing != null)
        {
            return ApplyToJobResult.Duplicate(existing.Id, existing.Status);
        }

        // 2. Recheck job open state immediately before apply
        var job = await _jobPostingRepository.GetByIdAsync(request.JobPostingId, ct);
        if (job == null || job.Status != DraftStatus.Published || (job.ExpiresAt.HasValue && job.ExpiresAt.Value <= DateTime.UtcNow))
        {
            return ApplyToJobResult.Fail(ApplicationErrorCodes.JobNotOpen, "Job posting is not open for applications.");
        }

        // 3. Evaluate readiness and hard blocks
        var readiness = await _readinessService.PrepareAsync(
            new PrepareJobApplicationRequest(request.CandidateProfileId, request.JobPostingId, request.ScreeningAnswers), ct);

        if (!readiness.IsReady)
        {
            if (readiness.HasAlreadyApplied)
            {
                var raced = await _applicationRepository.GetByCandidateAndJobAsync(request.CandidateProfileId, request.JobPostingId, ct);
                if (raced != null)
                    return ApplyToJobResult.Duplicate(raced.Id, raced.Status);
            }

            return ApplyToJobResult.Fail(
                readiness.ErrorCode ?? ApplicationErrorCodes.HardRequirementMissing,
                readiness.ErrorMessage ?? "Application readiness check failed.");
        }

        // 4. Build application entity + snapshot + answers
        var candidate = await _candidateProfileRepository.GetByIdAsync(request.CandidateProfileId, ct);
        var candidateJson = request.CandidateSnapshotJson ?? (candidate != null ? JsonSerializer.Serialize(new { candidate.Id, candidate.DisplayName }) : "{}");
        var jobJson = request.JobSnapshotJson ?? JsonSerializer.Serialize(new { job.Id, job.Title, job.OrganisationId, job.EngagementMode });

        var application = CandidateApplication.Create(
            request.CandidateProfileId,
            request.JobPostingId,
            request.Source);

        application.SetSnapshot(candidateJson, jobJson);

        if (request.ScreeningAnswers != null)
        {
            foreach (var ans in request.ScreeningAnswers)
            {
                var evalStatus = Enum.TryParse<AnswerEvaluationStatus>(ans.EvaluationStatus, true, out var status)
                    ? status
                    : AnswerEvaluationStatus.Pass;

                application.AddRequirementAnswer(
                    ApplicationRequirementType.Screening,
                    ans.RequirementKey,
                    ans.AnswerJson,
                    evalStatus);
            }
        }

        // 5. Persist atomically
        await _applicationRepository.AddAsync(application, ct);

        return ApplyToJobResult.Ok(application.Id, application.Status);
    }
}
