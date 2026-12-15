using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E04.Implement;
using IndiaWorks.Application.Features.E11.Implement;
using IndiaWorks.Domain.E11;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E11.Add;

/// <summary>
/// Evaluates optional CANDIDATE_SEARCH entitlement and enforces PII-free audit logging
/// for candidate search queries.
/// </summary>
public sealed class CandidateSearchEntitlementService(
    CandidateSearchService searchService,
    ICandidateSearchAuditRepository auditRepository,
    EntitlementEvaluator? entitlementEvaluator = null,
    ILogger<CandidateSearchEntitlementService>? logger = null)
{
    public const string EntitlementCode = "CANDIDATE_SEARCH";

    public async Task<CandidateSearchResult> SearchAsync(
        CandidateSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        logger?.LogInformation("Evaluating candidate search request for organisation {OrganisationId}", request.OrganisationId);

        // 1. Basic validation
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

        // 2. Evaluate optional CANDIDATE_SEARCH entitlement
        if (entitlementEvaluator != null)
        {
            var evalRequest = new EvaluateEntitlementRequest(request.OrganisationId, EntitlementCode);
            var evalResult = await entitlementEvaluator.EvaluateAsync(evalRequest, cancellationToken);

            if (!evalResult.IsSuccess)
            {
                logger?.LogWarning(
                    "CANDIDATE_SEARCH entitlement denied for organisation {OrgId}: {ErrorCode} - {ErrorMessage}",
                    request.OrganisationId,
                    evalResult.ErrorCode,
                    evalResult.ErrorMessage);

                return CandidateSearchResult.Failure(
                    evalResult.ErrorCode ?? CandidateSearchErrorCodes.Forbidden,
                    evalResult.ErrorMessage ?? "CANDIDATE_SEARCH entitlement denied.");
            }
        }

        // 3. Delegate to core candidate search service
        var searchResult = await searchService.SearchAsync(request, cancellationToken);

        // 4. Always record CandidateSearchAudit without candidate PII
        var filterHash = ComputeNonPiiFilterHash(request);
        var resultCount = searchResult.IsSuccess && searchResult.Page != null ? searchResult.Page.Items.Count : 0;

        var audit = CandidateSearchAudit.Create(
            organisationId: request.OrganisationId,
            employerUserAccountId: request.UserAccountId,
            filterHash: filterHash,
            resultCount: resultCount);

        await auditRepository.RecordAsync(audit, cancellationToken);
        logger?.LogInformation(
            "Recorded candidate search audit for organisation {OrgId}, result count: {Count}",
            request.OrganisationId,
            resultCount);

        return searchResult;
    }

    private static string ComputeNonPiiFilterHash(CandidateSearchRequest request)
    {
        var sb = new StringBuilder();
        if (request.RoleIds != null)
            sb.Append("roles:").Append(string.Join(",", request.RoleIds.OrderBy(x => x))).Append(';');
        if (request.SpecialisationIds != null)
            sb.Append("specs:").Append(string.Join(",", request.SpecialisationIds.OrderBy(x => x))).Append(';');
        if (request.City != null)
            sb.Append("city:").Append(request.City.Trim().ToLowerInvariant()).Append(';');
        if (request.State != null)
            sb.Append("state:").Append(request.State.Trim().ToLowerInvariant()).Append(';');
        if (request.MinExperienceMonths.HasValue)
            sb.Append("minexp:").Append(request.MinExperienceMonths.Value).Append(';');
        if (request.VerifiedOnly.HasValue)
            sb.Append("verified:").Append(request.VerifiedOnly.Value).Append(';');
        if (request.SkillIds != null)
            sb.Append("skills:").Append(string.Join(",", request.SkillIds.OrderBy(x => x))).Append(';');

        using var sha = SHA256.Create();
        var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
