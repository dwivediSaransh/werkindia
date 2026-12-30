using System.Security.Cryptography;
using System.Text;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E09;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E09.Implement;

public sealed class JobLinkService(
    IJobLinkRepository repository,
    TimeProvider clock,
    ILogger<JobLinkService> logger)
{
    private const string PublicJobOrigin = "https://jobleu.com";
    private const string InactiveMessage = "This public job link is currently inactive.";
    private const string MissingMessage = "Job public link was not found.";

    public async Task<CreateJobShareLinkResult> CreateShareLinkAsync(CreateJobShareLinkRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.JobPostingId == Guid.Empty)
            return CreateJobShareLinkResult.Fail(JobLinkErrorCodes.ValidationFailed, "Job posting is required.");
        if (!JobShareLink.IsValidChannel(request.Channel))
            return CreateJobShareLinkResult.Fail(JobLinkErrorCodes.ValidationFailed, "Channel must be a valid channel code.");
        if (request.CandidateProfileId == Guid.Empty)
            return CreateJobShareLinkResult.Fail(JobLinkErrorCodes.ValidationFailed, "Candidate profile ID cannot be empty.");

        try
        {
            var posting = await repository.GetPostingAsync(request.JobPostingId, cancellationToken);
            if (posting is null || Availability(posting) is not null)
                return CreateJobShareLinkResult.Fail(JobLinkErrorCodes.NotFound, "This job is unavailable.");

            var existing = await repository.GetPublicLinkByJobIdAsync(posting.Id, cancellationToken);
            if (existing is { IsActive: false })
                return CreateJobShareLinkResult.Fail(JobLinkErrorCodes.Inactive, InactiveMessage);

            var tokenBytes = Encoding.UTF8.GetBytes($"{posting.Id}_{request.Channel}_{Guid.NewGuid()}");
            var share = JobShareLink.Create(posting.Id, request.Channel, SHA256.HashData(tokenBytes),
                request.CandidateProfileId, clock.GetUtcNow().UtcDateTime);

            var link = existing ?? JobPublicLink.Create(posting.Id, GenerateShortCode(posting.Id));
            if (!await repository.TrySaveShareAsync(share, existing is null ? link : null, cancellationToken))
            {
                existing = await repository.GetPublicLinkByJobIdAsync(posting.Id, cancellationToken);
                if (existing is { IsActive: false })
                    return CreateJobShareLinkResult.Fail(JobLinkErrorCodes.Inactive, InactiveMessage);

                link = existing ?? JobPublicLink.Create(posting.Id, posting.Id.ToString("N"));
                if (!await repository.TrySaveShareAsync(share, existing is null ? link : null, cancellationToken))
                    return CreateJobShareLinkResult.Fail(JobLinkErrorCodes.InternalError, "Unable to create the share link.");
            }

            return CreateJobShareLinkResult.Ok(share.Id, WithShare(CanonicalUrl(link), share.Id));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError("Job share creation failed with {ErrorType}", ex.GetType().Name);
            return CreateJobShareLinkResult.Fail(JobLinkErrorCodes.InternalError, "Unable to create the share link.");
        }
    }

    public async Task<ResolvePublicJobResult> ResolvePublicJobAsync(string publicCode, CancellationToken cancellationToken = default,
        Guid? shareLinkId = null)
    {
        if (string.IsNullOrWhiteSpace(publicCode) || publicCode.Trim().Length > JobPublicLink.PublicCodeMaxLength)
            return ResolvePublicJobResult.Fail(JobLinkErrorCodes.ValidationFailed, "A valid public code is required.");

        try
        {
            var link = await repository.GetPublicLinkByCodeAsync(publicCode.Trim(), cancellationToken);
            var posting = link is null ? null : await repository.GetPostingAsync(link.JobPostingId, cancellationToken);
            if (link is null || posting is null || posting.Status is DraftStatus.Draft or DraftStatus.Submitted or DraftStatus.UnderReview)
                return ResolvePublicJobResult.Fail(JobLinkErrorCodes.NotFound, MissingMessage);
            if (!link.IsActive)
                return ResolvePublicJobResult.Fail(JobLinkErrorCodes.Inactive, InactiveMessage);
            if (Availability(posting) is { } error)
                return ResolvePublicJobResult.Fail(error, error == JobLinkErrorCodes.Expired
                    ? "This job posting has expired."
                    : InactiveMessage);

            if (shareLinkId is { } shareId)
            {
                var share = await repository.GetShareLinkAsync(shareId, cancellationToken);
                if (share is null || share.JobPostingId != posting.Id)
                    return ResolvePublicJobResult.Fail(JobLinkErrorCodes.NotFound, MissingMessage);
                if (share.IsRevoked)
                    return ResolvePublicJobResult.Fail(JobLinkErrorCodes.Inactive, InactiveMessage);
            }

            var canonical = CanonicalUrl(link);
            return ResolvePublicJobResult.Ok(posting.Id, posting.Title, link.Slug, posting.Status.ToString(), true,
                shareLinkId is { } resolvedShare ? WithShare(canonical, resolvedShare) : canonical);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError("Public job resolution failed with {ErrorType}", ex.GetType().Name);
            return ResolvePublicJobResult.Fail(JobLinkErrorCodes.InternalError, "Unable to resolve the public job link.");
        }
    }

    private string? Availability(JobPosting posting)
    {
        if (posting.Status == DraftStatus.Expired || posting.ExpiresAt <= clock.GetUtcNow().UtcDateTime)
            return JobLinkErrorCodes.Expired;
        return posting.Status == DraftStatus.Published ? null : JobLinkErrorCodes.Inactive;
    }

    private static string CanonicalUrl(JobPublicLink link) =>
        $"{PublicJobOrigin}/j/{Uri.EscapeDataString(link.PublicCode)}" +
        (string.IsNullOrEmpty(link.Slug) ? "" : "/" + Uri.EscapeDataString(link.Slug));

    private static string WithShare(string canonical, Guid shareId) => $"{canonical}?s={shareId:N}";

    private static string GenerateShortCode(Guid id)
    {
        var base64 = Convert.ToBase64String(id.ToByteArray()).Replace("+", "").Replace("/", "").Replace("=", "");
        return base64[..Math.Min(10, base64.Length)].ToUpperInvariant();
    }
}
