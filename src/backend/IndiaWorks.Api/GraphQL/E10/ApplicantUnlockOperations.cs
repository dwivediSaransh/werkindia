using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Api.Security;
using IndiaWorks.Application.Features.E04.Provision;
using IndiaWorks.Application.Features.E10.Implement;

namespace IndiaWorks.Api.GraphQL.E10;

[ExtendObjectType(OperationTypeNames.Query)]
public sealed class ApplicantUnlockQueries
{
    public Task<ApplicantUnlockAccess> JobApplicantAccess(
        Guid jobPostingId,
        Guid candidateProfileId,
        [Service] IHttpContextAccessor context,
        [Service] ApplicantUnlockService applicants,
        CancellationToken ct) =>
        ApplicantUnlockOperation.RunAsync(context,
            actor => applicants.ReadAsync(actor, jobPostingId, candidateProfileId, ct));
}

[ExtendObjectType(OperationTypeNames.Mutation)]
public sealed class ApplicantUnlockMutations
{
    public Task<ProvisionCandidateUnlockResult> UnlockJobApplicant(
        Guid jobPostingId,
        Guid candidateProfileId,
        [Service] IHttpContextAccessor context,
        [Service] ApplicantUnlockService applicants,
        CancellationToken ct) =>
        ApplicantUnlockOperation.RunAsync(context,
            actor => applicants.UnlockAsync(actor, jobPostingId, candidateProfileId, ct));
}

internal static class ApplicantUnlockOperation
{
    public static async Task<T> RunAsync<T>(IHttpContextAccessor context, Func<Guid, Task<T>> operation)
    {
        var actor = AuthenticatedCaller.Require(context);
        if (context.HttpContext?.User.FindFirst("persona")?.Value != "Employer")
            throw new GraphQLException(ErrorBuilder.New().SetCode("FORBIDDEN").SetMessage("Employer sign-in is required.").Build());

        try
        {
            return await operation(actor);
        }
        catch (ApplicantAccessException e)
        {
            throw new GraphQLException(ErrorBuilder.New().SetCode(e.Code).SetMessage(e.Message).Build());
        }
    }
}
