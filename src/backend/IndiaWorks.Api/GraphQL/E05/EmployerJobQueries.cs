using System.Security.Claims;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E02;

namespace IndiaWorks.Api.GraphQL.E05;

[ExtendObjectType(OperationTypeNames.Query)]
public sealed class EmployerJobQueries
{
    public async Task<JobPublicationDetails?> JobPublicationDetails(Guid jobPostingId, Guid organisationId,
        [Service] IHttpContextAccessor accessor, [Service] JobPublicationWorkflow workflow, CancellationToken ct)
    {
        var caller = IndiaWorks.Api.Security.AuthenticatedCaller.Require(accessor);
        return await workflow.DetailsAsync(jobPostingId, organisationId, caller, ct);
    }
    public async Task<IReadOnlyList<EmployerJobSummary>> MyJobs(
        Guid organisationId,
        [Service] IHttpContextAccessor accessor,
        [Service] IOrganisationMembershipRepository memberships,
        [Service] IJobPostingRepository jobs,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(accessor.HttpContext?.User.FindFirstValue("sub"), out var userId))
            throw new GraphQLException(ErrorBuilder.New().SetCode("UNAUTHENTICATED").SetMessage("Sign in to view jobs.").Build());
        var membership = await memberships.GetAsync(organisationId, userId, cancellationToken);
        if (membership is null || membership.Status != MembershipStatus.Active)
            throw new GraphQLException(ErrorBuilder.New().SetCode("FORBIDDEN").SetMessage("Active organisation membership is required.").Build());
        return await jobs.GetEmployerJobsAsync(organisationId, cancellationToken);
    }
}
