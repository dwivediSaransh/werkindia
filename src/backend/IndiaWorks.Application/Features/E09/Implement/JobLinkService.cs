using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E09;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E09.Implement;

/// <summary>
/// Service managing public job resolution, canonical short links, and attributed share links.
/// </summary>
public sealed class JobLinkService(
    IJobLinkRepository jobLinkRepository,
    ILogger<JobLinkService> logger)
{
    private const string BaseCanonicalUrl = "https://indiaworks.in/j/";

    public async Task<CreateJobShareLinkResult> CreateShareLinkAsync(
        CreateJobShareLinkRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.JobPostingId == Guid.Empty)
            return CreateJobShareLinkResult.Fail(JobLinkErrorCodes.ValidationFailed, "JobPostingId cannot be empty.");
        if (!JobShareLink.IsValidChannel(request.Channel))
            return CreateJobShareLinkResult.Fail(JobLinkErrorCodes.ValidationFailed, "Channel must be a valid channel code.");
        if (request.CandidateProfileId == Guid.Empty)
            return CreateJobShareLinkResult.Fail(JobLinkErrorCodes.ValidationFailed, "Candidate profile ID cannot be empty.");

        try
        {
            // Ensure public link exists for base short code
            var publicLink = await jobLinkRepository.GetPublicLinkByJobIdAsync(request.JobPostingId, cancellationToken);
            if (publicLink is null)
            {
                var code = GenerateShortCode(request.JobPostingId);
                publicLink = JobPublicLink.Create(request.JobPostingId, code);
                await jobLinkRepository.AddPublicLinkAsync(publicLink, cancellationToken);
            }

            var tokenBytes = Encoding.UTF8.GetBytes($"{request.JobPostingId}_{request.Channel}_{Guid.NewGuid()}");
            var tokenHash = SHA256.HashData(tokenBytes);

            var shareLink = JobShareLink.Create(
                request.JobPostingId,
                request.Channel,
                tokenHash,
                request.CandidateProfileId);

            await jobLinkRepository.AddShareLinkAsync(shareLink, cancellationToken);

            var shareUrl = $"{BaseCanonicalUrl}{publicLink.PublicCode}?s={shareLink.Id:N}";

            logger.LogInformation("Created share link {ShareLinkId} for job {JobId} via channel {Channel}",
                shareLink.Id, request.JobPostingId, shareLink.Channel);

            return CreateJobShareLinkResult.Ok(shareLink.Id, shareUrl);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating share link for job {JobId}", request.JobPostingId);
            return CreateJobShareLinkResult.Fail(JobLinkErrorCodes.InternalError, "An error occurred creating share link.");
        }
    }

    public async Task<ResolvePublicJobResult> ResolvePublicJobAsync(
        string publicCode,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(publicCode))
            return ResolvePublicJobResult.Fail(JobLinkErrorCodes.ValidationFailed, "PublicCode cannot be empty.");

        try
        {
            var publicLink = await jobLinkRepository.GetPublicLinkByCodeAsync(publicCode.Trim(), cancellationToken);
            if (publicLink is null)
            {
                logger.LogWarning("Public link with code {Code} not found.", publicCode);
                return ResolvePublicJobResult.Fail(JobLinkErrorCodes.NotFound, "Job public link was not found.");
            }

            if (!publicLink.IsActive)
            {
                return ResolvePublicJobResult.Fail(JobLinkErrorCodes.Inactive, "This public job link is currently inactive.");
            }

            var job = publicLink.JobPosting;
            var title = job?.Title ?? "IndiaWorks Job";
            var status = job?.Status.ToString() ?? "Unknown";

            // If job is expired or closed, report appropriate status
            if (job?.ExpiresAt.HasValue == true && job.ExpiresAt.Value < DateTime.UtcNow)
            {
                return ResolvePublicJobResult.Fail(JobLinkErrorCodes.Expired, "This job posting has expired.");
            }

            var canonicalUrl = $"{BaseCanonicalUrl}{publicLink.PublicCode}";
            return ResolvePublicJobResult.Ok(
                publicLink.JobPostingId,
                title,
                publicLink.Slug,
                status,
                publicLink.IsActive,
                canonicalUrl);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error resolving public job link code {Code}", publicCode);
            return ResolvePublicJobResult.Fail(JobLinkErrorCodes.InternalError, "An error occurred resolving public link.");
        }
    }

    private static string GenerateShortCode(Guid id)
    {
        var bytes = id.ToByteArray();
        var base64 = Convert.ToBase64String(bytes)
            .Replace("+", "")
            .Replace("/", "")
            .Replace("=", "");
        return base64.Length > 10 ? base64[..10].ToUpperInvariant() : base64.ToUpperInvariant();
    }
}
