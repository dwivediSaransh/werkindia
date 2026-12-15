using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E11;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E11.Implement;

/// <summary>
/// Projects canonical CandidateProfile aggregates into denormalized CandidateSearchProjection models.
/// Excludes sensitive personal contact data.
/// </summary>
public sealed class CandidateSearchProjectorService(
    ICandidateSearchProjectionWriteRepository projectionWriteRepository,
    ILogger<CandidateSearchProjectorService> logger)
{
    public async Task<ProjectCandidateResult> ProjectCandidateAsync(
        CandidateProfile profile,
        CancellationToken cancellationToken = default)
    {
        if (profile == null)
        {
            logger.LogWarning("ProjectCandidate rejected: CandidateProfile is null.");
            return ProjectCandidateResult.Failure(
                CandidateSearchErrorCodes.ValidationFailed,
                "Candidate profile cannot be null.");
        }

        // Map candidate profile to search projection
        var projection = MapToProjection(profile);

        await projectionWriteRepository.AddRangeAsync(new[] { projection }, cancellationToken);
        await projectionWriteRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Successfully projected candidate profile {ProfileId} into search index",
            profile.Id);

        return ProjectCandidateResult.Success(projection.ToReadModel());
    }

    private static CandidateSearchProjection MapToProjection(CandidateProfile profile)
    {
        // Strict exclusion of contact PII: only profile identity, display name, status, timestamps
        return CandidateSearchProjection.Create(
            candidateProfileId: profile.Id,
            userAccountId: profile.UserAccountId,
            displayName: profile.DisplayName,
            profileStatus: profile.ProfileStatus,
            visibilityStatus: profile.VisibilityStatus,
            discoverabilityStatus: profile.DiscoverabilityStatus,
            createdAt: profile.CreatedAt,
            lastActiveAt: profile.CreatedAt);
    }
}

/// <summary>
/// Result of projecting a candidate profile.
/// </summary>
public sealed record ProjectCandidateResult(
    bool IsSuccess,
    CandidateSearchReadModel? Projection,
    string? ErrorCode = null,
    string? ErrorMessage = null)
{
    public static ProjectCandidateResult Success(CandidateSearchReadModel projection) =>
        new(true, projection, null, null);

    public static ProjectCandidateResult Failure(string errorCode, string errorMessage) =>
        new(false, null, errorCode, errorMessage);
}