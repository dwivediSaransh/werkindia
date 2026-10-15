using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E11;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E11.Implement;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E11.Implement;

/// <summary>
/// Service for searching candidates based on organizational membership and search criteria.
/// </summary>
public sealed class CandidateSearchService(
    ICandidateSearchProjectionQueryRepository projectionRepository,
    IOrganisationRepository organisationRepository,
    Microsoft.Extensions.Logging.ILogger<CandidateSearchService>? logger = null)
{
    /// <summary>
    /// Searches for candidates based on the provided request.
    /// </summary>
    /// <param name="request">The search request containing organisation, filters, and pagination.</param>
    /// <param name="cancellationToken">Optional cancellation token.</param>
    /// <returns>Search result with candidates or error information.</returns>
    public async Task<CandidateSearchResult> SearchAsync(
        CandidateSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        logger?.LogInformation("SearchAsync started for organisation {OrganisationId}", request.OrganisationId);
        // 1. Validate request shape
        if (request.OrganisationId == Guid.Empty)
        {
            return CandidateSearchResult.Failure(
                CandidateSearchErrorCodes.ValidationFailed,
                "OrganisationId must not be empty.");
        }

        if (request.UserAccountId == Guid.Empty)
        {
            return CandidateSearchResult.Failure(
                CandidateSearchErrorCodes.ValidationFailed,
                "UserAccountId must not be empty.");
        }

        if (request.First <= 0)
        {
            return CandidateSearchResult.Failure(
                CandidateSearchErrorCodes.InvalidFilter,
                "First must be greater than zero.");
        }

        // 2. Authorize: check if the user is a member of the organisation
        bool isMember = await organisationRepository.IsUserOrganisationMemberAsync(
            request.OrganisationId,
            request.UserAccountId,
            cancellationToken);

        if (!isMember)
        {
            return CandidateSearchResult.Failure(
                CandidateSearchErrorCodes.Forbidden,
                "User is not a member of the specified organisation.");
        }

        // 3. Fetch all searchable candidate projections
        IEnumerable<CandidateSearchProjection> projections = await projectionRepository.GetAllAsync(cancellationToken);

        // 4. Execute the search using the domain query engine
        var searchFilter = new CandidateSearchFilter(
            RoleIds: request.RoleIds,
            SpecialisationIds: request.SpecialisationIds,
            WorkModes: request.WorkModes,
            EngagementModes: request.EngagementModes,
            City: request.City,
            State: request.State,
            GeographyId: request.GeographyId,
            MinExperienceMonths: request.MinExperienceMonths,
            MaxNoticePeriodDays: request.MaxNoticePeriodDays,
            VerifiedOnly: request.VerifiedOnly,
            LanguageCodes: request.LanguageCodes,
            SkillIds: request.SkillIds,
            CredentialTypeIds: request.CredentialTypeIds);

        var searchResult = CandidateSearchQueryEngine.Execute(
            projections,
            searchFilter,
            request.First,
            request.After,
            request.Sort);

        // 5. Map the engine result to application result
        if (searchResult.IsSuccess && searchResult.Value is { } value)
        {
            logger?.LogInformation("SearchAsync completed successfully with {Count} candidates.", value.Items.Count);
            return CandidateSearchResult.Success(value);
        }
        else
        {
            logger?.LogWarning("SearchAsync failed with error {ErrorCode}", searchResult.ErrorCode);
            return CandidateSearchResult.Failure(
                searchResult.ErrorCode ?? CandidateSearchErrorCodes.ValidationFailed,
                searchResult.ErrorMessage ?? "Search failed.");
        }
    }
}