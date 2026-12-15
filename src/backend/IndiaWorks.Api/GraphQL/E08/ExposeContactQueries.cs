using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Application.Features.E08.Implement;
using IndiaWorks.Api.GraphQL.E08.Types;

namespace IndiaWorks.Api.GraphQL.E08;

[ExtendObjectType(OperationTypeNames.Query)]
public sealed class CandidateContactQueries
{
    [GraphQLDescription("Checks candidate contact availability under employer contact windows, channels and application prerequisites.")]
    public async Task<CheckContactAvailabilityPayload> CheckContactAvailability(
        CheckContactAvailabilityInput input,
        [Service] JobContactPolicyService service,
        CancellationToken cancellationToken)
    {
        var request = new ContactAvailabilityRequest(input.CandidateProfileId, input.JobPostingId, input.Channel);
        var result = await service.CheckAvailabilityAsync(request, cancellationToken);

        return new CheckContactAvailabilityPayload
        {
            IsAllowed = result.IsAllowed,
            RequestedChannel = result.RequestedChannel,
            AllowedChannels = result.AllowedChannels,
            RequiresApplication = result.RequiresApplication,
            HasApplication = result.HasApplication,
            WindowStartTime = result.WindowStartTime?.ToString("HH:mm"),
            WindowEndTime = result.WindowEndTime?.ToString("HH:mm"),
            ErrorCode = result.ErrorCode,
            ErrorMessage = result.ErrorMessage
        };
    }
}
