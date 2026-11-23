using IndiaWorks.Domain.E05;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E05.Implement;

/// <summary>
/// Records a job publication event for a given job posting.
/// Validates that the job posting exists, creates the event, and persists it.
/// </summary>
public sealed class RecordJobPublicationEventService(
    IJobPostingRepository jobPostingRepository,
    IJobPublicationEventRepository jobPublicationEventRepository,
    ILogger<RecordJobPublicationEventService> logger)
{
    public async Task<RecordJobPublicationEventResult> RecordAsync(
        RecordJobPublicationEventRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate request fields
        if (request.JobPostingId == Guid.Empty)
        {
            logger.LogWarning("RecordJobPublicationEvent rejected: JobPostingId is empty.");
            return RecordJobPublicationEventResult.Fail(
                RecordJobPublicationEventErrorCodes.ValidationFailed,
                "JobPostingId must not be empty.");
        }

        if (!Enum.IsDefined(request.EventType))
        {
            logger.LogWarning(
                "RecordJobPublicationEvent rejected: unknown EventType {EventType} for JobPosting {JobId}.",
                request.EventType, request.JobPostingId);
            return RecordJobPublicationEventResult.Fail(
                RecordJobPublicationEventErrorCodes.InvalidEventType,
                "EventType must be a valid JobPublicationEventType.");
        }

        // 2. Verify the job posting exists
        var jobPosting = await jobPostingRepository.GetByIdAsync(request.JobPostingId, cancellationToken);

        if (jobPosting is null)
        {
            logger.LogWarning(
                "RecordJobPublicationEvent rejected: JobPosting {JobId} not found.",
                request.JobPostingId);
            return RecordJobPublicationEventResult.Fail(
                RecordJobPublicationEventErrorCodes.JobPostingNotFound,
                $"Job posting {request.JobPostingId} not found.",
                request.JobPostingId);
        }

        // 3. Create the event
        var @event = JobPublicationEvent.Create(request.JobPostingId, request.EventType);

        // 4. Persist transactionally
        await jobPublicationEventRepository.AddAsync(@event, cancellationToken);
        await jobPublicationEventRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "JobPublicationEvent {EventId} of type {EventType} recorded for JobPosting {JobId}.",
            @event.Id, @event.EventType, request.JobPostingId);

        return RecordJobPublicationEventResult.Ok(@event.Id, request.JobPostingId, @event.EventType);
    }
}
