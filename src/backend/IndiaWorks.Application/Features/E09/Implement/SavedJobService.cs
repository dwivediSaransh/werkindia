using System.Globalization;
using IndiaWorks.Domain.E09;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E09.Implement;

public sealed class SavedJobService(ISavedJobRepository savedJobRepository, ILogger<SavedJobService> logger)
{
    private const string AccessDenied = "Saved jobs belong to the signed-in candidate.";
    private const string ProfileRequired = "Create a candidate profile before saving a job.";

    public async Task<SaveJobResult> SaveJobAsync(Guid caller, SaveJobRequest request, CancellationToken cancellationToken = default)
    {
        if (caller == Guid.Empty || request.CandidateProfileId == Guid.Empty || request.JobPostingId == Guid.Empty)
            return SaveJobResult.Fail(SavedJobErrorCodes.ValidationFailed, "Candidate and job are required.");

        try
        {
            var (profileId, allowed) = await ResolveProfileAsync(caller, request.CandidateProfileId, cancellationToken);
            if (!allowed) return SaveJobResult.Fail(SavedJobErrorCodes.Forbidden, AccessDenied);
            if (profileId is null) return SaveJobResult.Fail(SavedJobErrorCodes.NotFound, ProfileRequired);
            if (!await savedJobRepository.IsOpenPostingAsync(request.JobPostingId, cancellationToken))
                return SaveJobResult.Fail(SavedJobErrorCodes.NotFound, "This job is unavailable.");

            var saved = SavedJob.Create(profileId.Value, request.JobPostingId);
            var added = await savedJobRepository.TryAddAsync(saved, cancellationToken);
            return SaveJobResult.Ok(alreadySaved: !added);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError("Saved job write failed with {ErrorType}", ex.GetType().Name);
            return SaveJobResult.Fail(SavedJobErrorCodes.InternalError, "Unable to save this job.");
        }
    }

    public async Task<UnsaveJobResult> UnsaveJobAsync(Guid caller, UnsaveJobRequest request, CancellationToken cancellationToken = default)
    {
        if (caller == Guid.Empty || request.CandidateProfileId == Guid.Empty || request.JobPostingId == Guid.Empty)
            return UnsaveJobResult.Fail(SavedJobErrorCodes.ValidationFailed, "Candidate and job are required.");

        try
        {
            var (profileId, allowed) = await ResolveProfileAsync(caller, request.CandidateProfileId, cancellationToken);
            if (!allowed) return UnsaveJobResult.Fail(SavedJobErrorCodes.Forbidden, AccessDenied);
            if (profileId is null) return UnsaveJobResult.Ok(wasSaved: false);

            var removed = await savedJobRepository.RemoveAsync(profileId.Value, request.JobPostingId, cancellationToken);
            return UnsaveJobResult.Ok(wasSaved: removed);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError("Saved job removal failed with {ErrorType}", ex.GetType().Name);
            return UnsaveJobResult.Fail(SavedJobErrorCodes.InternalError, "Unable to remove this saved job.");
        }
    }

    public async Task<MySavedJobsResult> GetMySavedJobsAsync(Guid caller, Guid candidateProfileId, int first = 20,
        string? after = null, CancellationToken cancellationToken = default)
    {
        if (caller == Guid.Empty || candidateProfileId == Guid.Empty)
            return MySavedJobsResult.Fail(SavedJobErrorCodes.ValidationFailed, "Candidate is required.");

        var skip = 0;
        if (!string.IsNullOrWhiteSpace(after) &&
            !int.TryParse(after, NumberStyles.None, CultureInfo.InvariantCulture, out skip))
            return MySavedJobsResult.Fail(SavedJobErrorCodes.InvalidCursor, "Invalid saved jobs cursor.");

        try
        {
            var (profileId, allowed) = await ResolveProfileAsync(caller, candidateProfileId, cancellationToken);
            if (!allowed) return MySavedJobsResult.Fail(SavedJobErrorCodes.Forbidden, AccessDenied);
            if (profileId is null) return MySavedJobsResult.Ok([], 0);

            var totalCount = await savedJobRepository.CountByCandidateAsync(profileId.Value, cancellationToken);
            var items = await savedJobRepository.GetByCandidateAsync(
                profileId.Value, skip, Math.Clamp(first, 1, 100), cancellationToken);
            var next = items.Count > 0 && skip < totalCount - items.Count
                ? (skip + items.Count).ToString(CultureInfo.InvariantCulture)
                : null;
            return MySavedJobsResult.Ok(
                items.Select(x => new SavedJobSummary(x.CandidateProfileId, x.JobPostingId, x.SavedAt)).ToArray(),
                totalCount, next);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError("Saved job list failed with {ErrorType}", ex.GetType().Name);
            return MySavedJobsResult.Fail(SavedJobErrorCodes.InternalError, "Unable to retrieve saved jobs.");
        }
    }

    private async Task<(Guid? ProfileId, bool Allowed)> ResolveProfileAsync(Guid caller, Guid suppliedId,
        CancellationToken cancellationToken)
    {
        var profileId = await savedJobRepository.FindProfileIdAsync(caller, cancellationToken);

        // The existing web client also sends the authenticated user's account ID.
        return (profileId, suppliedId == caller || suppliedId == profileId);
    }
}
