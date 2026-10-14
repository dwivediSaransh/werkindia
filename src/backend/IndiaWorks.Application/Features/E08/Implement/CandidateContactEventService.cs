using System;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E08;

namespace IndiaWorks.Application.Features.E08.Implement;

public interface ICandidateContactEventService
{
    Task<RecordContactEventResult> RecordContactEventAsync(RecordContactEventRequest request, CancellationToken ct = default);
}

public sealed class CandidateContactEventService : ICandidateContactEventService
{
    private readonly IJobContactPolicyRepository _repository;
    private readonly IJobContactPolicyService _contactPolicyService;

    public CandidateContactEventService(
        IJobContactPolicyRepository repository,
        IJobContactPolicyService contactPolicyService)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _contactPolicyService = contactPolicyService ?? throw new ArgumentNullException(nameof(contactPolicyService));
    }

    public async Task<RecordContactEventResult> RecordContactEventAsync(
        RecordContactEventRequest request,
        CancellationToken ct = default)
    {
        if (request.CandidateProfileId == Guid.Empty)
            return RecordContactEventResult.Fail(ContactPolicyErrorCodes.ValidationFailed, "CandidateProfileId cannot be empty.");
        if (request.JobPostingId == Guid.Empty)
            return RecordContactEventResult.Fail(ContactPolicyErrorCodes.ValidationFailed, "JobPostingId cannot be empty.");

        // Check availability policy
        var availability = await _contactPolicyService.CheckAvailabilityAsync(
            new ContactAvailabilityRequest(request.CandidateProfileId, request.JobPostingId, request.Channel),
            ct);

        if (!availability.IsAllowed)
        {
            return RecordContactEventResult.Fail(
                availability.ErrorCode ?? ContactPolicyErrorCodes.ContactNotAvailable,
                availability.ErrorMessage ?? "Contact is not permitted under current policy.");
        }

        // Create contact event entity
        var contactEvent = CandidateContactEvent.Create(
            request.CandidateProfileId,
            request.JobPostingId,
            request.Channel,
            request.CandidateApplicationId,
            request.Outcome ?? "Initiated");

        await _repository.RecordContactEventAsync(contactEvent, ct);

        return RecordContactEventResult.Ok(contactEvent.Id);
    }
}
