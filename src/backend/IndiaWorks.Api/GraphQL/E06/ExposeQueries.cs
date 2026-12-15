using System.Security.Claims;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Application.Features.E06.Implement;
using Microsoft.AspNetCore.Http;

namespace IndiaWorks.Api.GraphQL.E06;

/// <summary>
/// GraphQL queries for candidate profile operations.
/// </summary>
[ExtendObjectType(OperationTypeNames.Query)]
public sealed class ExposeQueries
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ExposeQueries(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    /// <summary>
    /// Returns the candidate's own progressive profile.
    /// </summary>
    public async Task<GetMyCandidateProfileResult> MeCandidateProfile(
        [Service] GetMyCandidateProfileService service,
        Guid? callerUserAccountId = null,
        Guid? candidateProfileId = null,
        string? correlationId = null,
        CancellationToken cancellationToken = default)
    {
        var callerId = ResolveCallerUserId(callerUserAccountId);
        if (callerId == Guid.Empty)
        {
            return GetMyCandidateProfileResult.Fail("FORBIDDEN", "Unauthenticated or missing caller user account identifier.");
        }

        var request = new GetMyCandidateProfileRequest(
            CallerUserAccountId: callerId,
            CandidateProfileId: candidateProfileId,
            CorrelationId: correlationId);

        return await service.GetAsync(request, cancellationToken);
    }

    private Guid ResolveCallerUserId(Guid? explicitUserId)
        => IndiaWorks.Api.Security.AuthenticatedCaller.Require(_httpContextAccessor, explicitUserId);

}