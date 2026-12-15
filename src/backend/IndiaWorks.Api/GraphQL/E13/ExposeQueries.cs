using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Execution;
using HotChocolate.Types;
using IndiaWorks.Api.GraphQL.E13.Types;
using IndiaWorks.Application.Features.E13.Create;
using IndiaWorks.Application.Features.E13.Queue;
using IndiaWorks.Application.Features.E13.Verification;
using IndiaWorks.Domain.E13;
using Microsoft.AspNetCore.Http;

namespace IndiaWorks.Api.GraphQL.E13;

/// <summary>
/// GraphQL queries for admin moderation and organisation verification (IW8-249, IW8-251).
/// </summary>
[ExtendObjectType(OperationTypeNames.Query)]
public sealed class JobModerationQueueQueries
{
    [GraphQLDescription("Lists pending job moderation reviews with pagination.")]
    public async Task<IndiaWorks.Api.GraphQL.E13.Types.JobModerationQueueConnection> JobModerationQueue(
        int first = 20,
        string? after = null,
        [Service] JobModerationQueueService service = default!,
        [Service] IHttpContextAccessor accessor = default!)
    {
        IndiaWorks.Api.Security.AuthenticatedCaller.RequireAdmin(accessor);
        first = Math.Clamp(first, 1, 100);
        var applicationConnection = await service.GetPendingReviewsAsync(first, after);

        var graphQLEdges = applicationConnection.Edges
            .Select(edge => new IndiaWorks.Api.GraphQL.E13.Types.JobModerationQueueEdge(
                edge.Cursor,
                new IndiaWorks.Api.GraphQL.E13.Types.JobModerationQueueNode(
                    edge.Node.JobPostingId,
                    edge.Node.JobTitle,
                    edge.Node.OrganisationName,
                    edge.Node.Status.ToString(),
                    edge.Node.Reason,
                    edge.Node.CreatedAt,
                    edge.Node.UpdatedAt)))
            .ToList();

        return new IndiaWorks.Api.GraphQL.E13.Types.JobModerationQueueConnection(
            graphQLEdges,
            new IndiaWorks.Api.GraphQL.E10.Types.PageInfoDto(
                applicationConnection.PageInfo.HasNextPage,
                applicationConnection.PageInfo.HasPreviousPage,
                applicationConnection.PageInfo.StartCursor,
                applicationConnection.PageInfo.EndCursor),
            applicationConnection.TotalCount);
    }

    [GraphQLDescription("Gets organisation verification evidence metadata, identifier details, and commercial fingerprint status (IW8-251).")]
    public async Task<OrganisationVerificationEvidencePayload> OrganisationVerificationEvidence(
        Guid organisationId,
        Guid? callerUserAccountId,
        [Service] OrganisationVerificationAdminService service,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken cancellationToken)
    {
        var callerId = IndiaWorks.Api.Security.AuthenticatedCaller.RequireAdmin(httpContextAccessor, callerUserAccountId);

        var result = await service.GetVerificationEvidenceAsync(organisationId, callerId, cancellationToken);
        if (!result.Success)
        {
            throw new GraphQLException(
                ErrorBuilder.New()
                    .SetMessage(result.ErrorMessage ?? "Failed to retrieve organisation verification evidence.")
                    .SetCode(result.ErrorCode ?? OrganisationVerificationErrorCodes.ValidationFailed)
                    .Build());
        }

        var identifiers = result.Identifiers
            .Select(i => new OrganisationIdentifierEvidence(
                i.Id,
                i.IdentifierType,
                i.MaskedDisplay,
                i.VerificationStatus,
                i.VerificationSource,
                i.VerifiedAt,
                i.CreatedAt))
            .ToList();

        var fingerprint = new CommercialFingerprintStatus(
            result.CommercialFingerprint.HasFingerprint,
            result.CommercialFingerprint.FingerprintHex,
            result.CommercialFingerprint.VerifiedIdentifierCount);

        return new OrganisationVerificationEvidencePayload(
            result.OrganisationId,
            result.LegalName,
            result.TradeName,
            result.VerificationStatus,
            fingerprint,
            identifiers);
    }

    private static Guid? ResolveCallerUserId(IHttpContextAccessor httpContextAccessor)
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user is null) return null;

        var sub = user.FindFirstValue(ClaimTypes.NameIdentifier) ??
                  user.FindFirstValue("sub");

        if (Guid.TryParse(sub, out var guid))
        {
            return guid;
        }

        return null;
    }
}
