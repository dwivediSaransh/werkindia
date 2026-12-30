using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Api.GraphQL.E05.Types;
using IndiaWorks.Domain.E05;

namespace IndiaWorks.Api.GraphQL.E05;

/// <summary>
/// GraphQL mutations for create/update job draft operations.
/// </summary>
[ExtendObjectType(OperationTypeNames.Mutation)]
public sealed class ExposeMutations(IHttpContextAccessor accessor)
{
    public async Task<JobTermsResult> SaveJobTerms(JobTermsRequest input, [Service] JobPublicationWorkflow service, CancellationToken ct)
    {
        IndiaWorks.Api.Security.AuthenticatedCaller.Require(accessor, input.CallerUserAccountId);
        return await service.SaveTermsAsync(input, ct);
    }
    public async Task<JobTermsResult> ActivateFreeEvaluation(Guid organisationId, [Service] JobPublicationWorkflow service, CancellationToken ct)
    {
        var caller = IndiaWorks.Api.Security.AuthenticatedCaller.Require(accessor);
        return await service.ActivateFreeEvaluationAsync(organisationId, caller, ct);
    }

    /// <summary>
    /// Creates a new JobPosting draft for an organisation after validating
    /// active membership and canonical taxonomy references.
    /// </summary>
    public async Task<CreateJobDraftPayload> CreateJobDraft(
        CreateJobDraftInput input,
        [Service] CreateJobDraftService service,
        CancellationToken cancellationToken)
    {
        IndiaWorks.Api.Security.AuthenticatedCaller.Require(accessor, input.CallerUserAccountId);
        if (input.OrganisationId == Guid.Empty)
        {
            return new CreateJobDraftPayload
            {
                IsSuccess = false,
                ErrorCode = "VALIDATION_FAILED",
                ErrorMessage = "OrganisationId must not be empty."
            };
        }

        if (input.CallerUserAccountId == Guid.Empty)
        {
            return new CreateJobDraftPayload
            {
                IsSuccess = false,
                ErrorCode = "VALIDATION_FAILED",
                ErrorMessage = "CallerUserAccountId must not be empty."
            };
        }

        if (string.IsNullOrWhiteSpace(input.Title))
        {
            return new CreateJobDraftPayload
            {
                IsSuccess = false,
                ErrorCode = "VALIDATION_FAILED",
                ErrorMessage = "Title must not be empty."
            };
        }

        if (string.IsNullOrWhiteSpace(input.Description))
        {
            return new CreateJobDraftPayload
            {
                IsSuccess = false,
                ErrorCode = "VALIDATION_FAILED",
                ErrorMessage = "Description must not be empty."
            };
        }

        if (!Enum.TryParse<EngagementMode>(input.EngagementMode, ignoreCase: true, out var engagementMode))
        {
            return new CreateJobDraftPayload
            {
                IsSuccess = false,
                ErrorCode = "VALIDATION_FAILED",
                ErrorMessage = $"Invalid EngagementMode: {input.EngagementMode}."
            };
        }

        var urgency = input.Urgency != null
            ? (Enum.TryParse<Urgency>(input.Urgency, ignoreCase: true, out var u) ? u : Urgency.Normal)
            : Urgency.Normal;

        var request = new CreateJobDraftRequest(
            OrganisationId: input.OrganisationId,
            CallerUserAccountId: input.CallerUserAccountId,
            Title: input.Title.Trim(),
            Description: input.Description.Trim(),
            EngagementMode: engagementMode,
            RoleId: input.RoleId,
            SpecialisationId: input.SpecialisationId,
            WorkContextId: input.WorkContextId,
            VacancyCount: input.VacancyCount,
            Urgency: urgency,
            ExpiresAt: input.ExpiresAt,
            Locations: MapLocations(input.Locations),
            Requirements: input.Requirements);

        var result = await service.CreateAsync(request, cancellationToken);

        return new CreateJobDraftPayload
        {
            IsSuccess = result.IsSuccess,
            JobPostingId = result.JobPostingId,
            Title = result.Title,
            Status = result.Status?.ToString(),
            OrganisationId = result.OrganisationId,
            ErrorCode = result.ErrorCode,
            ErrorMessage = result.ErrorMessage,
            ErrorField = result.ErrorField
        };
    }

    /// <summary>
    /// Updates an existing JobPosting draft. Patches only editable fields
    /// when the posting is in a mutable state.
    /// </summary>
    public async Task<UpdateJobDraftPayload> UpdateJobDraft(
        UpdateJobDraftInput input,
        [Service] UpdateJobDraftService service,
        CancellationToken cancellationToken)
    {
        IndiaWorks.Api.Security.AuthenticatedCaller.Require(accessor, input.CallerUserAccountId);
        if (input.JobPostingId == Guid.Empty)
        {
            return new UpdateJobDraftPayload
            {
                IsSuccess = false,
                ErrorCode = "VALIDATION_FAILED",
                ErrorMessage = "JobPostingId must not be empty."
            };
        }

        if (input.OrganisationId == Guid.Empty)
        {
            return new UpdateJobDraftPayload
            {
                IsSuccess = false,
                ErrorCode = "VALIDATION_FAILED",
                ErrorMessage = "OrganisationId must not be empty."
            };
        }

        if (input.CallerUserAccountId == Guid.Empty)
        {
            return new UpdateJobDraftPayload
            {
                IsSuccess = false,
                ErrorCode = "VALIDATION_FAILED",
                ErrorMessage = "CallerUserAccountId must not be empty."
            };
        }

        EngagementMode? engagementMode = null;
        if (input.EngagementMode != null)
        {
            if (!Enum.TryParse<EngagementMode>(input.EngagementMode, ignoreCase: true, out var em))
            {
                return new UpdateJobDraftPayload
                {
                    IsSuccess = false,
                    ErrorCode = "VALIDATION_FAILED",
                    ErrorMessage = $"Invalid EngagementMode: {input.EngagementMode}."
                };
            }
            engagementMode = em;
        }

        Urgency? urgency = null;
        if (input.Urgency != null)
        {
            if (Enum.TryParse<Urgency>(input.Urgency, ignoreCase: true, out var u))
            {
                urgency = u;
            }
        }

        var request = new UpdateJobDraftRequest(
            JobPostingId: input.JobPostingId,
            OrganisationId: input.OrganisationId,
            CallerUserAccountId: input.CallerUserAccountId,
            Title: input.Title,
            Description: input.Description,
            EngagementMode: engagementMode,
            RoleId: input.RoleId,
            SpecialisationId: input.SpecialisationId,
            WorkContextId: input.WorkContextId,
            VacancyCount: input.VacancyCount,
            Urgency: urgency,
            ExpiresAt: input.ExpiresAt,
            Locations: MapLocations(input.Locations),
            Requirements: input.Requirements);

        var result = await service.UpdateAsync(request, cancellationToken);

        return new UpdateJobDraftPayload
        {
            IsSuccess = result.IsSuccess,
            JobPostingId = result.JobPostingId,
            Title = result.Title,
            Status = result.Status?.ToString(),
            OrganisationId = result.OrganisationId,
            ErrorCode = result.ErrorCode,
            ErrorMessage = result.ErrorMessage,
            ErrorField = result.ErrorField
        };
    }

    private static IReadOnlyList<DraftJobLocationInput>? MapLocations(IReadOnlyList<JobDraftLocationInput>? locations)
        => locations?.Select(location => new DraftJobLocationInput(location.GeographyId, location.CandidateRadiusKm)).ToArray();

    /// <summary>
    /// Publishes a job posting after validating membership, entitlement, and moderation.
    /// </summary>
    public async Task<JobLifecyclePayload> PublishJob(
        JobLifecycleInput input,
        [Service] JobPublicationWorkflow service,
        CancellationToken cancellationToken)
    {
        IndiaWorks.Api.Security.AuthenticatedCaller.Require(accessor, input.CallerUserAccountId);
        var request = new JobLifecycleRequest(
            input.JobPostingId, input.OrganisationId, input.CallerUserAccountId);
        var result = await service.TransitionAsync(request, "publish", cancellationToken);

        return new JobLifecyclePayload
        {
            IsSuccess = result.IsSuccess,
            JobPostingId = result.JobPostingId,
            Status = result.NewStatus?.ToString(),
            EventType = result.EventType?.ToString(),
            OrganisationId = input.OrganisationId,
            ErrorCode = result.ErrorCode,
            ErrorMessage = result.ErrorMessage
        };
    }

    /// <summary>
    /// Pauses a published job posting.
    /// </summary>
    public async Task<JobLifecyclePayload> PauseJob(
        JobLifecycleInput input,
        [Service] JobPublicationWorkflow service,
        CancellationToken cancellationToken)
    {
        IndiaWorks.Api.Security.AuthenticatedCaller.Require(accessor, input.CallerUserAccountId);
        var request = new JobLifecycleRequest(
            input.JobPostingId, input.OrganisationId, input.CallerUserAccountId);
        var result = await service.TransitionAsync(request, "pause", cancellationToken);

        return new JobLifecyclePayload
        {
            IsSuccess = result.IsSuccess,
            JobPostingId = result.JobPostingId,
            Status = result.NewStatus?.ToString(),
            EventType = result.EventType?.ToString(),
            OrganisationId = input.OrganisationId,
            ErrorCode = result.ErrorCode,
            ErrorMessage = result.ErrorMessage
        };
    }

    /// <summary>
    /// Resumes a paused job posting.
    /// </summary>
    public async Task<JobLifecyclePayload> ResumeJob(
        JobLifecycleInput input,
        [Service] JobPublicationWorkflow service,
        CancellationToken cancellationToken)
    {
        IndiaWorks.Api.Security.AuthenticatedCaller.Require(accessor, input.CallerUserAccountId);
        var request = new JobLifecycleRequest(
            input.JobPostingId, input.OrganisationId, input.CallerUserAccountId);
        var result = await service.TransitionAsync(request, "resume", cancellationToken);

        return new JobLifecyclePayload
        {
            IsSuccess = result.IsSuccess,
            JobPostingId = result.JobPostingId,
            Status = result.NewStatus?.ToString(),
            EventType = result.EventType?.ToString(),
            OrganisationId = input.OrganisationId,
            ErrorCode = result.ErrorCode,
            ErrorMessage = result.ErrorMessage
        };
    }

    /// <summary>
    /// Closes a job posting.
    /// </summary>
    public async Task<JobLifecyclePayload> CloseJob(
        JobLifecycleInput input,
        [Service] JobPublicationWorkflow service,
        CancellationToken cancellationToken)
    {
        IndiaWorks.Api.Security.AuthenticatedCaller.Require(accessor, input.CallerUserAccountId);
        var request = new JobLifecycleRequest(
            input.JobPostingId, input.OrganisationId, input.CallerUserAccountId);
        var result = await service.TransitionAsync(request, "close", cancellationToken);

        return new JobLifecyclePayload
        {
            IsSuccess = result.IsSuccess,
            JobPostingId = result.JobPostingId,
            Status = result.NewStatus?.ToString(),
            EventType = result.EventType?.ToString(),
            OrganisationId = input.OrganisationId,
            ErrorCode = result.ErrorCode,
            ErrorMessage = result.ErrorMessage
        };
    }

    /// <summary>
    /// Marks a published job posting as filled.
    /// </summary>
    public async Task<JobLifecyclePayload> MarkFilled(
        JobLifecycleInput input,
        [Service] JobPublicationWorkflow service,
        CancellationToken cancellationToken)
    {
        IndiaWorks.Api.Security.AuthenticatedCaller.Require(accessor, input.CallerUserAccountId);
        var request = new JobLifecycleRequest(
            input.JobPostingId, input.OrganisationId, input.CallerUserAccountId);
        var result = await service.TransitionAsync(request, "fill", cancellationToken);

        return new JobLifecyclePayload
        {
            IsSuccess = result.IsSuccess,
            JobPostingId = result.JobPostingId,
            Status = result.NewStatus?.ToString(),
            EventType = result.EventType?.ToString(),
            OrganisationId = input.OrganisationId,
            ErrorCode = result.ErrorCode,
            ErrorMessage = result.ErrorMessage
        };
    }
}
