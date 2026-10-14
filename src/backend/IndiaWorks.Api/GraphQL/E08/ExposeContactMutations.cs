using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Application.Features.E08.Implement;
using IndiaWorks.Api.GraphQL.E08.Types;

namespace IndiaWorks.Api.GraphQL.E08;

[ExtendObjectType(OperationTypeNames.Mutation)]
public sealed class CandidateContactMutations
{
    [GraphQLDescription("Audits candidate direct outreach attempt (Call, WhatsApp, Chat, SMS) and verifies contact policy.")]
    public async Task<RecordCandidateContactEventPayload> RecordCandidateContactEvent(
        RecordCandidateContactEventInput input,
        [Service] CandidateContactEventService service,
        CancellationToken cancellationToken)
    {
        var request = new RecordContactEventRequest(
            input.CandidateProfileId,
            input.JobPostingId,
            input.Channel,
            input.CandidateApplicationId,
            input.Outcome);

        var result = await service.RecordContactEventAsync(request, cancellationToken);

        return new RecordCandidateContactEventPayload
        {
            Success = result.Success,
            EventId = result.EventId,
            ErrorCode = result.ErrorCode,
            ErrorMessage = result.ErrorMessage
        };
    }
}
