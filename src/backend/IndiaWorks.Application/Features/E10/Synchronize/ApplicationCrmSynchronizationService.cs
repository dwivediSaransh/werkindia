using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E08;
using IndiaWorks.Domain.E10;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E10.Synchronize;

public sealed class ApplicationCrmSynchronizationService : IApplicationCrmSynchronizationService
{
    private readonly IApplicationCrmSynchronizationRepository _repository;
    private readonly ILogger<ApplicationCrmSynchronizationService> _logger;

    public ApplicationCrmSynchronizationService(
        IApplicationCrmSynchronizationRepository repository,
        ILogger<ApplicationCrmSynchronizationService> logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<ApplicationCrmSyncResult> ShortlistAsync(
        SynchronizeShortlistRequest request,
        CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));

        return await ExecuteSyncAsync(
            request.OrganisationId,
            request.ApplicationId,
            request.CallerUserId,
            newAppStatus: ApplicationStatus.Shortlisted,
            newStage: RelationshipStage.Screening,
            eventType: ApplicationEventType.Shortlisted,
            details: new { action = "SHORTLISTED", notes = request.Notes },
            ct);
    }

    public async Task<ApplicationCrmSyncResult> RecordContactAsync(
        SynchronizeContactRequest request,
        CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));

        if (string.IsNullOrWhiteSpace(request.Channel))
            return ApplicationCrmSyncResult.Fail(ApplicationCrmSyncErrorCodes.ValidationFailed, "Channel cannot be empty.");

        return await ExecuteSyncAsync(
            request.OrganisationId,
            request.ApplicationId,
            request.CallerUserId,
            newAppStatus: null, // Keeps current application status
            newStage: RelationshipStage.Contacted,
            eventType: ApplicationEventType.StatusChanged,
            details: new { action = "CONTACTED", channel = request.Channel, details = request.Details },
            ct);
    }

    public async Task<ApplicationCrmSyncResult> RecordInterviewScheduledAsync(
        SynchronizeInterviewRequest request,
        CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));

        if (request.InterviewId == Guid.Empty)
            return ApplicationCrmSyncResult.Fail(ApplicationCrmSyncErrorCodes.ValidationFailed, "InterviewId cannot be empty.");

        return await ExecuteSyncAsync(
            request.OrganisationId,
            request.ApplicationId,
            request.CallerUserId,
            newAppStatus: ApplicationStatus.UnderReview,
            newStage: RelationshipStage.Interviewing,
            eventType: ApplicationEventType.Reviewed,
            details: new
            {
                action = "INTERVIEW_SCHEDULED",
                interviewId = request.InterviewId,
                interviewType = request.InterviewType,
                startAt = request.ScheduledStartAt,
                notes = request.Notes
            },
            ct);
    }

    public async Task<ApplicationCrmSyncResult> RecordOfferExtendedAsync(
        SynchronizeOfferRequest request,
        CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));

        if (request.OfferId == Guid.Empty)
            return ApplicationCrmSyncResult.Fail(ApplicationCrmSyncErrorCodes.ValidationFailed, "OfferId cannot be empty.");

        return await ExecuteSyncAsync(
            request.OrganisationId,
            request.ApplicationId,
            request.CallerUserId,
            newAppStatus: null, // Offer state is tracked by JobOffer entity
            newStage: RelationshipStage.Offered,
            eventType: ApplicationEventType.StatusChanged,
            details: new { action = "OFFER_EXTENDED", offerId = request.OfferId, notes = request.Notes },
            ct);
    }

    public async Task<ApplicationCrmSyncResult> RecordHiredAsync(
        SynchronizeHireRequest request,
        CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));

        return await ExecuteSyncAsync(
            request.OrganisationId,
            request.ApplicationId,
            request.CallerUserId,
            newAppStatus: ApplicationStatus.Hired,
            newStage: RelationshipStage.Hired,
            eventType: ApplicationEventType.Hired,
            details: new { action = "HIRED", notes = request.Notes },
            ct);
    }

    public async Task<ApplicationCrmSyncResult> RecordRejectedAsync(
        SynchronizeRejectRequest request,
        CancellationToken ct = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));

        return await ExecuteSyncAsync(
            request.OrganisationId,
            request.ApplicationId,
            request.CallerUserId,
            newAppStatus: ApplicationStatus.Rejected,
            newStage: RelationshipStage.Rejected,
            eventType: ApplicationEventType.Rejected,
            details: new { action = "REJECTED", reason = request.Reason },
            ct);
    }

    private async Task<ApplicationCrmSyncResult> ExecuteSyncAsync(
        Guid organisationId,
        Guid applicationId,
        Guid callerUserId,
        ApplicationStatus? newAppStatus,
        string newStage,
        ApplicationEventType eventType,
        object details,
        CancellationToken ct)
    {
        if (organisationId == Guid.Empty)
            return ApplicationCrmSyncResult.Fail(ApplicationCrmSyncErrorCodes.ValidationFailed, "OrganisationId cannot be empty.");

        if (applicationId == Guid.Empty)
            return ApplicationCrmSyncResult.Fail(ApplicationCrmSyncErrorCodes.ValidationFailed, "ApplicationId cannot be empty.");

        // Authorize caller membership
        if (callerUserId != Guid.Empty)
        {
            var isMember = await _repository.IsUserOrganisationMemberAsync(organisationId, callerUserId, ct);
            if (!isMember)
            {
                _logger.LogWarning("Forbidden: User {UserId} is not an authorized member of organisation {OrgId}.",
                    callerUserId, organisationId);
                return ApplicationCrmSyncResult.Fail(ApplicationCrmSyncErrorCodes.Forbidden, "User is not an authorized member of the organisation.");
            }
        }

        // Tenancy check: application and its job belong to organisation
        var application = await _repository.GetApplicationWithEventsAndJobAsync(applicationId, ct);
        if (application == null)
        {
            return ApplicationCrmSyncResult.Fail(ApplicationCrmSyncErrorCodes.NotFound, $"Application '{applicationId}' was not found.");
        }

        if (application.JobPosting == null || application.JobPosting.OrganisationId != organisationId)
        {
            _logger.LogWarning("Forbidden: Application {AppId} does not belong to organisation {OrgId}.",
                applicationId, organisationId);
            return ApplicationCrmSyncResult.Fail(ApplicationCrmSyncErrorCodes.Forbidden, "Application does not belong to the organisation.");
        }

        var detailsJson = JsonSerializer.Serialize(details);
        var now = DateTime.UtcNow;

        // 1. Update application status if transitioning
        if (newAppStatus.HasValue && newAppStatus.Value != application.Status)
        {
            application.UpdateStatus(newAppStatus.Value, ApplicationActorType.Employer, callerUserId, now);
        }
        else
        {
            // Append audit event without status transition
            application.AddEvent(
                eventType,
                ApplicationActorType.Employer,
                callerUserId,
                detailsJson,
                now);
        }

        // 2. Synchronize or create EmployerCandidateRelationship
        var relationship = await _repository.GetRelationshipAsync(organisationId, application.CandidateProfileId, ct);
        if (relationship == null)
        {
            relationship = EmployerCandidateRelationship.Create(
                organisationId: organisationId,
                candidateProfileId: application.CandidateProfileId,
                stage: newStage,
                source: RelationshipSource.Application,
                ownerUserAccountId: callerUserId,
                interactionTime: now);

            relationship.LinkJob(application.JobPostingId, application.Id, now);
            await _repository.AddRelationshipAsync(relationship, ct);
        }
        else
        {
            relationship.UpdateStage(newStage, now);
            relationship.LinkJob(application.JobPostingId, application.Id, now);
        }

        // 3. Persist atomically
        await _repository.SaveChangesAsync(ct);

        _logger.LogInformation("Synchronized application {AppId} to status {Status} and relationship to stage {Stage}.",
            application.Id, application.Status, newStage);

        return ApplicationCrmSyncResult.Ok(
            application.Id,
            application.Status,
            newStage,
            application.Events.Count);
    }
}
