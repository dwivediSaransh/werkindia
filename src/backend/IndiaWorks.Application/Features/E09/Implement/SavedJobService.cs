using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E09;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E09.Implement;

/// <summary>
/// Service managing candidate saved jobs.
/// Provides idempotent save, idempotent unsave, and scoped query operations.
/// </summary>
public sealed class SavedJobService(
    ISavedJobRepository savedJobRepository,
    ILogger<SavedJobService> logger)
{
    public async Task<SaveJobResult> SaveJobAsync(
        SaveJobRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.CandidateProfileId == Guid.Empty)
            return SaveJobResult.Fail(SavedJobErrorCodes.ValidationFailed, "CandidateProfileId cannot be empty.");
        if (request.JobPostingId == Guid.Empty)
            return SaveJobResult.Fail(SavedJobErrorCodes.ValidationFailed, "JobPostingId cannot be empty.");

        try
        {
            var alreadySaved = await savedJobRepository.ExistsAsync(
                request.CandidateProfileId, request.JobPostingId, cancellationToken);

            if (alreadySaved)
            {
                logger.LogInformation("Job {JobId} already saved by candidate {CandidateId} (idempotent)",
                    request.JobPostingId, request.CandidateProfileId);
                return SaveJobResult.Ok(alreadySaved: true);
            }

            var savedJob = SavedJob.Create(request.CandidateProfileId, request.JobPostingId);
            await savedJobRepository.AddAsync(savedJob, cancellationToken);

            logger.LogInformation("Job {JobId} successfully saved by candidate {CandidateId}",
                request.JobPostingId, request.CandidateProfileId);

            return SaveJobResult.Ok(alreadySaved: false);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error saving job {JobId} for candidate {CandidateId}",
                request.JobPostingId, request.CandidateProfileId);
            return SaveJobResult.Fail(SavedJobErrorCodes.InternalError, "An unexpected error occurred while saving the job.");
        }
    }

    public async Task<UnsaveJobResult> UnsaveJobAsync(
        UnsaveJobRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.CandidateProfileId == Guid.Empty)
            return UnsaveJobResult.Fail(SavedJobErrorCodes.ValidationFailed, "CandidateProfileId cannot be empty.");
        if (request.JobPostingId == Guid.Empty)
            return UnsaveJobResult.Fail(SavedJobErrorCodes.ValidationFailed, "JobPostingId cannot be empty.");

        try
        {
            var existing = await savedJobRepository.GetAsync(
                request.CandidateProfileId, request.JobPostingId, cancellationToken);

            if (existing is null)
            {
                logger.LogInformation("Job {JobId} was not saved by candidate {CandidateId} (idempotent unsave)",
                    request.JobPostingId, request.CandidateProfileId);
                return UnsaveJobResult.Ok(wasSaved: false);
            }

            await savedJobRepository.RemoveAsync(existing, cancellationToken);

            logger.LogInformation("Job {JobId} unsaved by candidate {CandidateId}",
                request.JobPostingId, request.CandidateProfileId);

            return UnsaveJobResult.Ok(wasSaved: true);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error unsaving job {JobId} for candidate {CandidateId}",
                request.JobPostingId, request.CandidateProfileId);
            return UnsaveJobResult.Fail(SavedJobErrorCodes.InternalError, "An unexpected error occurred while unsaving the job.");
        }
    }

    public async Task<MySavedJobsResult> GetMySavedJobsAsync(
        Guid candidateProfileId,
        int first = 20,
        string? after = null,
        CancellationToken cancellationToken = default)
    {
        if (candidateProfileId == Guid.Empty)
            return MySavedJobsResult.Fail(SavedJobErrorCodes.ValidationFailed, "CandidateProfileId cannot be empty.");

        int skip = 0;
        if (!string.IsNullOrWhiteSpace(after) && int.TryParse(after, out var parsedSkip) && parsedSkip >= 0)
        {
            skip = parsedSkip;
        }

        var pageSize = Math.Clamp(first, 1, 100);

        try
        {
            var totalCount = await savedJobRepository.CountByCandidateAsync(candidateProfileId, cancellationToken);
            var items = await savedJobRepository.GetByCandidateAsync(candidateProfileId, skip, pageSize, cancellationToken);

            var dtos = items.Select(x => new SavedJobSummary(x.CandidateProfileId, x.JobPostingId, x.SavedAt)).ToList();

            string? nextCursor = (skip + items.Count < totalCount) ? (skip + items.Count).ToString() : null;

            return MySavedJobsResult.Ok(dtos, totalCount, nextCursor);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error retrieving saved jobs for candidate {CandidateId}", candidateProfileId);
            return MySavedJobsResult.Fail(SavedJobErrorCodes.InternalError, "An error occurred retrieving saved jobs.");
        }
    }
}
