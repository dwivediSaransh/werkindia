using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E10;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E10.Implement;

public sealed class InterviewSchedulingService : IInterviewSchedulingService
{
    private readonly IInterviewSchedulingRepository _repository;
    private readonly ILogger<InterviewSchedulingService> _logger;

    public InterviewSchedulingService(
        IInterviewSchedulingRepository repository,
        ILogger<InterviewSchedulingService> logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<InterviewSchedulingResult> ScheduleInterviewAsync(
        ScheduleInterviewRequest request,
        CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.OrganisationId == Guid.Empty)
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.ValidationFailed, "OrganisationId cannot be empty.");

        if (request.ApplicationId == Guid.Empty)
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.ValidationFailed, "ApplicationId cannot be empty.");

        if (request.ScheduledByUserAccountId == Guid.Empty)
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.ValidationFailed, "ScheduledByUserAccountId cannot be empty.");

        if (string.IsNullOrWhiteSpace(request.InterviewType))
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.ValidationFailed, "InterviewType cannot be empty.");

        var normalizedType = request.InterviewType.Trim().ToUpperInvariant();
        if (!InterviewType.IsValid(normalizedType))
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.ValidationFailed, $"Invalid interview type: '{request.InterviewType}'.");

        if (request.StartAt == default)
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.ValidationFailed, "StartAt must be a valid date/time.");

        if (request.EndAt.HasValue && request.EndAt.Value < request.StartAt)
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.ValidationFailed, "EndAt cannot be earlier than StartAt.");

        // Authorization check: Verify caller membership
        var isMember = await _repository.IsUserOrganisationMemberAsync(request.OrganisationId, request.ScheduledByUserAccountId, ct);
        if (!isMember)
        {
            _logger.LogWarning("Forbidden: User {UserId} is not an authorized member of organisation {OrgId}.",
                request.ScheduledByUserAccountId, request.OrganisationId);
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.Forbidden, "User is not an authorized member of the organisation.");
        }

        // Tenancy check: Verify application exists and belongs to organisation's job
        var application = await _repository.GetApplicationWithJobAsync(request.ApplicationId, ct);
        if (application == null)
        {
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.NotFound, $"Application '{request.ApplicationId}' was not found.");
        }

        if (application.JobPosting == null || application.JobPosting.OrganisationId != request.OrganisationId)
        {
            _logger.LogWarning("Forbidden: Application {AppId} does not belong to organisation {OrgId}.",
                request.ApplicationId, request.OrganisationId);
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.Forbidden, "Application does not belong to the organisation.");
        }

        try
        {
            var interview = Interview.Create(
                candidateApplicationId: request.ApplicationId,
                organisationId: request.OrganisationId,
                scheduledByUserAccountId: request.ScheduledByUserAccountId,
                interviewType: normalizedType,
                scheduledStartAt: request.StartAt,
                scheduledEndAt: request.EndAt,
                timeZoneId: request.Timezone,
                locationText: request.LocationText,
                meetingUrlEncrypted: request.MeetingUrlEncrypted,
                notes: request.Notes);

            await _repository.AddAsync(interview, ct);
            await _repository.SaveChangesAsync(ct);

            _logger.LogInformation("Successfully scheduled interview {InterviewId} for application {AppId} in organisation {OrgId}.",
                interview.Id, request.ApplicationId, request.OrganisationId);

            return InterviewSchedulingResult.Ok(InterviewDto.FromDomain(interview));
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Validation error while scheduling interview for application {AppId}.", request.ApplicationId);
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.ValidationFailed, ex.Message);
        }
    }

    public async Task<InterviewSchedulingResult> RescheduleInterviewAsync(
        RescheduleInterviewRequest request,
        CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.OrganisationId == Guid.Empty)
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.ValidationFailed, "OrganisationId cannot be empty.");

        if (request.InterviewId == Guid.Empty)
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.ValidationFailed, "InterviewId cannot be empty.");

        if (request.CallerUserId != Guid.Empty)
        {
            var isMember = await _repository.IsUserOrganisationMemberAsync(request.OrganisationId, request.CallerUserId, ct);
            if (!isMember)
            {
                _logger.LogWarning("Forbidden: Caller {UserId} is not authorized for organisation {OrgId}.",
                    request.CallerUserId, request.OrganisationId);
                return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.Forbidden, "User is not an authorized member of the organisation.");
            }
        }

        var interview = await _repository.GetByIdAsync(request.InterviewId, ct);
        if (interview == null)
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.NotFound, $"Interview '{request.InterviewId}' was not found.");

        if (interview.OrganisationId != request.OrganisationId)
        {
            _logger.LogWarning("Forbidden: Interview {InterviewId} does not belong to organisation {OrgId}.",
                request.InterviewId, request.OrganisationId);
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.Forbidden, "Interview does not belong to the organisation.");
        }

        try
        {
            interview.Reschedule(
                newStartAt: request.NewStartAt,
                newEndAt: request.NewEndAt,
                newTimeZoneId: request.Timezone,
                newLocationText: request.LocationText,
                notes: request.Notes);

            await _repository.UpdateAsync(interview, ct);
            await _repository.SaveChangesAsync(ct);

            _logger.LogInformation("Successfully rescheduled interview {InterviewId}.", interview.Id);
            return InterviewSchedulingResult.Ok(InterviewDto.FromDomain(interview));
        }
        catch (InvalidOperationException ex)
        {
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.Conflict, ex.Message);
        }
        catch (ArgumentException ex)
        {
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.ValidationFailed, ex.Message);
        }
    }

    public async Task<InterviewSchedulingResult> CancelInterviewAsync(
        CancelInterviewRequest request,
        CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.OrganisationId == Guid.Empty)
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.ValidationFailed, "OrganisationId cannot be empty.");

        if (request.InterviewId == Guid.Empty)
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.ValidationFailed, "InterviewId cannot be empty.");

        if (request.CallerUserId != Guid.Empty)
        {
            var isMember = await _repository.IsUserOrganisationMemberAsync(request.OrganisationId, request.CallerUserId, ct);
            if (!isMember)
            {
                return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.Forbidden, "User is not an authorized member of the organisation.");
            }
        }

        var interview = await _repository.GetByIdAsync(request.InterviewId, ct);
        if (interview == null)
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.NotFound, $"Interview '{request.InterviewId}' was not found.");

        if (interview.OrganisationId != request.OrganisationId)
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.Forbidden, "Interview does not belong to the organisation.");

        try
        {
            interview.Cancel(request.Reason);
            await _repository.UpdateAsync(interview, ct);
            await _repository.SaveChangesAsync(ct);

            _logger.LogInformation("Successfully cancelled interview {InterviewId}.", interview.Id);
            return InterviewSchedulingResult.Ok(InterviewDto.FromDomain(interview));
        }
        catch (InvalidOperationException ex)
        {
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.Conflict, ex.Message);
        }
    }

    public async Task<InterviewSchedulingResult> CompleteInterviewAsync(
        CompleteInterviewRequest request,
        CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.OrganisationId == Guid.Empty)
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.ValidationFailed, "OrganisationId cannot be empty.");

        if (request.InterviewId == Guid.Empty)
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.ValidationFailed, "InterviewId cannot be empty.");

        if (request.CallerUserId != Guid.Empty)
        {
            var isMember = await _repository.IsUserOrganisationMemberAsync(request.OrganisationId, request.CallerUserId, ct);
            if (!isMember)
            {
                return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.Forbidden, "User is not an authorized member of the organisation.");
            }
        }

        var interview = await _repository.GetByIdAsync(request.InterviewId, ct);
        if (interview == null)
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.NotFound, $"Interview '{request.InterviewId}' was not found.");

        if (interview.OrganisationId != request.OrganisationId)
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.Forbidden, "Interview does not belong to the organisation.");

        try
        {
            interview.Complete(request.Outcome, request.Notes);
            await _repository.UpdateAsync(interview, ct);
            await _repository.SaveChangesAsync(ct);

            _logger.LogInformation("Successfully completed interview {InterviewId} with outcome {Outcome}.", interview.Id, request.Outcome);
            return InterviewSchedulingResult.Ok(InterviewDto.FromDomain(interview));
        }
        catch (InvalidOperationException ex)
        {
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.Conflict, ex.Message);
        }
        catch (ArgumentException ex)
        {
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.ValidationFailed, ex.Message);
        }
    }

    public async Task<InterviewListResult> GetInterviewsByApplicationAsync(
        Guid organisationId,
        Guid applicationId,
        Guid? callerUserId = null,
        CancellationToken ct = default)
    {
        if (organisationId == Guid.Empty)
            return InterviewListResult.Fail(InterviewSchedulingErrorCodes.ValidationFailed, "OrganisationId cannot be empty.");

        if (applicationId == Guid.Empty)
            return InterviewListResult.Fail(InterviewSchedulingErrorCodes.ValidationFailed, "ApplicationId cannot be empty.");

        if (callerUserId.HasValue && callerUserId.Value != Guid.Empty)
        {
            var isMember = await _repository.IsUserOrganisationMemberAsync(organisationId, callerUserId.Value, ct);
            if (!isMember)
            {
                return InterviewListResult.Fail(InterviewSchedulingErrorCodes.Forbidden, "User is not an authorized member of the organisation.");
            }
        }

        var application = await _repository.GetApplicationWithJobAsync(applicationId, ct);
        if (application == null)
            return InterviewListResult.Fail(InterviewSchedulingErrorCodes.NotFound, $"Application '{applicationId}' was not found.");

        if (application.JobPosting == null || application.JobPosting.OrganisationId != organisationId)
            return InterviewListResult.Fail(InterviewSchedulingErrorCodes.Forbidden, "Application does not belong to the organisation.");

        var interviews = await _repository.GetByApplicationIdAsync(applicationId, ct);
        var dtos = interviews.Select(InterviewDto.FromDomain).ToList();

        return InterviewListResult.Ok(dtos);
    }

    public async Task<InterviewSchedulingResult> GetInterviewByIdAsync(
        Guid organisationId,
        Guid interviewId,
        Guid? callerUserId = null,
        CancellationToken ct = default)
    {
        if (organisationId == Guid.Empty)
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.ValidationFailed, "OrganisationId cannot be empty.");

        if (interviewId == Guid.Empty)
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.ValidationFailed, "InterviewId cannot be empty.");

        if (callerUserId.HasValue && callerUserId.Value != Guid.Empty)
        {
            var isMember = await _repository.IsUserOrganisationMemberAsync(organisationId, callerUserId.Value, ct);
            if (!isMember)
            {
                return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.Forbidden, "User is not an authorized member of the organisation.");
            }
        }

        var interview = await _repository.GetByIdAsync(interviewId, ct);
        if (interview == null)
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.NotFound, $"Interview '{interviewId}' was not found.");

        if (interview.OrganisationId != organisationId)
            return InterviewSchedulingResult.Fail(InterviewSchedulingErrorCodes.Forbidden, "Interview does not belong to the organisation.");

        return InterviewSchedulingResult.Ok(InterviewDto.FromDomain(interview));
    }
}
