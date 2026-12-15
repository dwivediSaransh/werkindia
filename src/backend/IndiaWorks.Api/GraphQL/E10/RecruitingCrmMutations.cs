using System;
using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Api.GraphQL.E10.Types;
using IndiaWorks.Application.Features.E10.Implement;
using Microsoft.AspNetCore.Http;

namespace IndiaWorks.Api.GraphQL.E10;

[ExtendObjectType(OperationTypeNames.Mutation)]
public sealed class RecruitingCrmMutations
{
    public async Task<EmployerCandidateRelationshipType> UpsertEmployerCandidateStage(
        EmployerCandidateStageInput input,
        [Service] IRecruitingRelationshipStageService stageService,
        [Service] IRecruitingRelationshipStageRepository relationshipRepo,
        [Service] IEmployerCandidateNotesRepository notesRepo,
        [Service] IEmployerCandidateTagsRepository tagsRepo,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken ct = default)
    {
        if (input == null)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("Input is required.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        var callerId = RecruitingCrmQueries.ResolveCallerUserId(httpContextAccessor);

        var request = new RecruitingRelationshipStageRequest(
            input.OrganisationId,
            input.CandidateProfileId,
            input.Stage,
            input.Source,
            input.JobPostingId,
            OwnerUserAccountId: input.OwnerUserAccountId,
            CallerUserId: callerId);

        var result = await stageService.UpsertStageAsync(request, ct);

        if (!result.IsSuccess)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Failed to update candidate stage.")
                .SetCode(result.ErrorCode ?? "MUTATION_FAILED")
                .Build());
        }

        var rel = await relationshipRepo.GetRelationshipAsync(input.OrganisationId, input.CandidateProfileId, ct);
        if (rel == null)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("Relationship not found after update.")
                .SetCode("NOT_FOUND")
                .Build());
        }

        return await RecruitingCrmQueries.BuildRelationshipTypeAsync(rel, notesRepo, tagsRepo, ct);
    }

    public async Task<EmployerCandidateRelationshipType> AssignEmployerCandidateOwner(
        Guid organisationId,
        Guid candidateProfileId,
        Guid? ownerUserAccountId,
        [Service] IRecruiterOwnerAssignmentService ownerService,
        [Service] IRecruitingRelationshipStageRepository relationshipRepo,
        [Service] IEmployerCandidateNotesRepository notesRepo,
        [Service] IEmployerCandidateTagsRepository tagsRepo,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken ct = default)
    {
        var callerId = RecruitingCrmQueries.ResolveCallerUserId(httpContextAccessor);

        var request = new AssignRecruiterOwnerRequest(
            organisationId,
            candidateProfileId,
            ownerUserAccountId,
            CallerUserId: callerId);

        var result = await ownerService.AssignOwnerAsync(request, ct);

        if (!result.IsSuccess)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Failed to assign recruiter owner.")
                .SetCode(result.ErrorCode ?? "MUTATION_FAILED")
                .Build());
        }

        var rel = await relationshipRepo.GetRelationshipAsync(organisationId, candidateProfileId, ct);
        return await RecruitingCrmQueries.BuildRelationshipTypeAsync(rel!, notesRepo, tagsRepo, ct);
    }

    public async Task<EmployerCandidateNoteType> AddEmployerCandidateNote(
        Guid relationshipId,
        string note,
        [Service] IEmployerCandidateNotesService notesService,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken ct = default)
    {
        var authorId = RecruitingCrmQueries.ResolveCallerUserId(httpContextAccessor) ?? Guid.Empty;

        var request = new CreateEmployerCandidateNoteRequest(
            relationshipId,
            authorId,
            note);

        var result = await notesService.CreateNoteAsync(request, ct);

        if (!result.IsSuccess)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Failed to add note.")
                .SetCode(result.ErrorCode ?? "MUTATION_FAILED")
                .Build());
        }

        var n = result.Note!;
        return new EmployerCandidateNoteType(n.Id, n.RelationshipId, n.Note, n.AuthorUserAccountId, n.CreatedAt);
    }

    public async Task<EmployerCandidateTagType> AddEmployerCandidateTag(
        Guid organisationId,
        string name,
        [Service] IEmployerCandidateTagsService tagsService,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken ct = default)
    {
        var callerId = RecruitingCrmQueries.ResolveCallerUserId(httpContextAccessor);

        var request = new CreateEmployerCandidateTagRequest(
            organisationId,
            name,
            CallerUserId: callerId);

        var result = await tagsService.CreateTagAsync(request, ct);

        if (!result.IsSuccess)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Failed to add tag.")
                .SetCode(result.ErrorCode ?? "MUTATION_FAILED")
                .Build());
        }

        var t = result.Tag!;
        return new EmployerCandidateTagType(t.Id, t.OrganisationId, t.Name, t.CreatedAt);
    }

    public async Task<EmployerCandidateRelationshipType> TagEmployerCandidate(
        Guid relationshipId,
        Guid tagId,
        [Service] IEmployerCandidateTagsService tagsService,
        [Service] IEmployerCandidateTagsRepository tagsRepo,
        [Service] IEmployerCandidateNotesRepository notesRepo,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken ct = default)
    {
        var assigningUserId = RecruitingCrmQueries.ResolveCallerUserId(httpContextAccessor) ?? Guid.Empty;

        var request = new AssignEmployerCandidateTagRequest(
            relationshipId,
            tagId,
            assigningUserId);

        var result = await tagsService.AssignTagAsync(request, ct);

        if (!result.IsSuccess)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Failed to tag candidate.")
                .SetCode(result.ErrorCode ?? "MUTATION_FAILED")
                .Build());
        }

        var rel = await tagsRepo.GetRelationshipByIdAsync(relationshipId, ct);
        return await RecruitingCrmQueries.BuildRelationshipTypeAsync(rel!, notesRepo, tagsRepo, ct);
    }

    public async Task<EmployerCandidateRelationshipType> UntagEmployerCandidate(
        Guid relationshipId,
        Guid tagId,
        [Service] IEmployerCandidateTagsService tagsService,
        [Service] IEmployerCandidateTagsRepository tagsRepo,
        [Service] IEmployerCandidateNotesRepository notesRepo,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken ct = default)
    {
        var callerId = RecruitingCrmQueries.ResolveCallerUserId(httpContextAccessor);

        var request = new UnassignEmployerCandidateTagRequest(
            relationshipId,
            tagId,
            CallerUserId: callerId);

        var result = await tagsService.UnassignTagAsync(request, ct);

        if (!result.IsSuccess)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Failed to untag candidate.")
                .SetCode(result.ErrorCode ?? "MUTATION_FAILED")
                .Build());
        }

        var rel = await tagsRepo.GetRelationshipByIdAsync(relationshipId, ct);
        return await RecruitingCrmQueries.BuildRelationshipTypeAsync(rel!, notesRepo, tagsRepo, ct);
    }

    public async Task<CandidateInterviewType> ScheduleInterview(
        ScheduleInterviewInput input,
        [Service] IInterviewSchedulingService interviewService,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken ct = default)
    {
        if (input == null)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("Input is required.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        var callerId = RecruitingCrmQueries.ResolveCallerUserId(httpContextAccessor) ?? Guid.Empty;

        var request = new ScheduleInterviewRequest(
            OrganisationId: input.OrganisationId,
            ApplicationId: input.ApplicationId,
            ScheduledByUserAccountId: callerId,
            InterviewType: input.InterviewType,
            StartAt: input.StartAt,
            EndAt: input.EndAt,
            Timezone: input.Timezone,
            LocationText: input.LocationText,
            Notes: input.Notes);

        var result = await interviewService.ScheduleInterviewAsync(request, ct);
        if (!result.Success)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Failed to schedule interview.")
                .SetCode(result.ErrorCode ?? "MUTATION_FAILED")
                .Build());
        }

        var dto = result.Interview!;
        return new CandidateInterviewType(
            dto.Id,
            dto.ApplicationId,
            dto.OrganisationId,
            dto.InterviewType,
            dto.ScheduledStartAt,
            dto.ScheduledEndAt,
            dto.TimeZoneId,
            dto.LocationText,
            dto.Status,
            dto.Outcome,
            dto.Notes,
            dto.CreatedAt,
            dto.UpdatedAt);
    }

    public async Task<CandidateInterviewType> RescheduleInterview(
        RescheduleInterviewInput input,
        [Service] IInterviewSchedulingService interviewService,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken ct = default)
    {
        if (input == null)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("Input is required.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        var callerId = RecruitingCrmQueries.ResolveCallerUserId(httpContextAccessor) ?? Guid.Empty;

        var request = new RescheduleInterviewRequest(
            OrganisationId: input.OrganisationId,
            InterviewId: input.InterviewId,
            CallerUserId: callerId,
            NewStartAt: input.StartAt,
            NewEndAt: input.EndAt,
            Timezone: input.Timezone,
            LocationText: input.LocationText,
            Notes: input.Notes);

        var result = await interviewService.RescheduleInterviewAsync(request, ct);
        if (!result.Success)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Failed to reschedule interview.")
                .SetCode(result.ErrorCode ?? "MUTATION_FAILED")
                .Build());
        }

        var dto = result.Interview!;
        return new CandidateInterviewType(
            dto.Id,
            dto.ApplicationId,
            dto.OrganisationId,
            dto.InterviewType,
            dto.ScheduledStartAt,
            dto.ScheduledEndAt,
            dto.TimeZoneId,
            dto.LocationText,
            dto.Status,
            dto.Outcome,
            dto.Notes,
            dto.CreatedAt,
            dto.UpdatedAt);
    }

    public async Task<CandidateInterviewType> CancelInterview(
        CancelInterviewInput input,
        [Service] IInterviewSchedulingService interviewService,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken ct = default)
    {
        if (input == null)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("Input is required.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        var callerId = RecruitingCrmQueries.ResolveCallerUserId(httpContextAccessor) ?? Guid.Empty;

        var request = new CancelInterviewRequest(
            OrganisationId: input.OrganisationId,
            InterviewId: input.InterviewId,
            CallerUserId: callerId,
            Reason: input.Reason);

        var result = await interviewService.CancelInterviewAsync(request, ct);
        if (!result.Success)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Failed to cancel interview.")
                .SetCode(result.ErrorCode ?? "MUTATION_FAILED")
                .Build());
        }

        var dto = result.Interview!;
        return new CandidateInterviewType(
            dto.Id,
            dto.ApplicationId,
            dto.OrganisationId,
            dto.InterviewType,
            dto.ScheduledStartAt,
            dto.ScheduledEndAt,
            dto.TimeZoneId,
            dto.LocationText,
            dto.Status,
            dto.Outcome,
            dto.Notes,
            dto.CreatedAt,
            dto.UpdatedAt);
    }

    public async Task<CandidateInterviewType> CompleteInterview(
        CompleteInterviewInput input,
        [Service] IInterviewSchedulingService interviewService,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken ct = default)
    {
        if (input == null)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("Input is required.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        var callerId = RecruitingCrmQueries.ResolveCallerUserId(httpContextAccessor) ?? Guid.Empty;

        var request = new CompleteInterviewRequest(
            OrganisationId: input.OrganisationId,
            InterviewId: input.InterviewId,
            CallerUserId: callerId,
            Outcome: input.Outcome,
            Notes: input.Notes);

        var result = await interviewService.CompleteInterviewAsync(request, ct);
        if (!result.Success)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Failed to complete interview.")
                .SetCode(result.ErrorCode ?? "MUTATION_FAILED")
                .Build());
        }

        var dto = result.Interview!;
        return new CandidateInterviewType(
            dto.Id,
            dto.ApplicationId,
            dto.OrganisationId,
            dto.InterviewType,
            dto.ScheduledStartAt,
            dto.ScheduledEndAt,
            dto.TimeZoneId,
            dto.LocationText,
            dto.Status,
            dto.Outcome,
            dto.Notes,
            dto.CreatedAt,
            dto.UpdatedAt);
    }

    public async Task<CandidateJobOfferType> CreateJobOffer(
        CreateJobOfferInput input,
        [Service] IJobOfferLifecycleService offerService,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken ct = default)
    {
        if (input == null)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("Input is required.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        var callerId = RecruitingCrmQueries.ResolveCallerUserId(httpContextAccessor) ?? Guid.Empty;

        var request = new CreateJobOfferRequest(
            OrganisationId: input.OrganisationId,
            ApplicationId: input.ApplicationId,
            CreatedByUserAccountId: callerId,
            OfferedCompensationJson: input.OfferedCompensationJson,
            ProposedStartDate: input.ProposedStartDate,
            ExpiresAt: input.ExpiresAt,
            Notes: input.Notes,
            Status: input.Status);

        var result = await offerService.CreateOfferAsync(request, ct);
        if (!result.Success)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Failed to create job offer.")
                .SetCode(result.ErrorCode ?? "MUTATION_FAILED")
                .Build());
        }

        return MapOffer(result.Offer!);
    }

    public async Task<CandidateJobOfferType> SendJobOffer(
        SendJobOfferInput input,
        [Service] IJobOfferLifecycleService offerService,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken ct = default)
    {
        if (input == null)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("Input is required.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        var callerId = RecruitingCrmQueries.ResolveCallerUserId(httpContextAccessor) ?? Guid.Empty;

        var request = new SendJobOfferRequest(
            OrganisationId: input.OrganisationId,
            OfferId: input.OfferId,
            CallerUserId: callerId,
            ExpiresAt: input.ExpiresAt);

        var result = await offerService.SendOfferAsync(request, ct);
        if (!result.Success)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Failed to send job offer.")
                .SetCode(result.ErrorCode ?? "MUTATION_FAILED")
                .Build());
        }

        return MapOffer(result.Offer!);
    }

    public async Task<CandidateJobOfferType> WithdrawJobOffer(
        WithdrawJobOfferInput input,
        [Service] IJobOfferLifecycleService offerService,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken ct = default)
    {
        if (input == null)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("Input is required.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        var callerId = RecruitingCrmQueries.ResolveCallerUserId(httpContextAccessor) ?? Guid.Empty;

        var request = new WithdrawJobOfferRequest(
            OrganisationId: input.OrganisationId,
            OfferId: input.OfferId,
            CallerUserId: callerId,
            Reason: input.Reason);

        var result = await offerService.WithdrawOfferAsync(request, ct);
        if (!result.Success)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Failed to withdraw job offer.")
                .SetCode(result.ErrorCode ?? "MUTATION_FAILED")
                .Build());
        }

        return MapOffer(result.Offer!);
    }

    public async Task<CandidateJobOfferType> AcceptJobOffer(
        AcceptJobOfferInput input,
        [Service] IJobOfferLifecycleService offerService,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken ct = default)
    {
        if (input == null)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("Input is required.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        var callerId = RecruitingCrmQueries.ResolveCallerUserId(httpContextAccessor) ?? Guid.Empty;

        var request = new AcceptJobOfferRequest(
            OrganisationId: input.OrganisationId,
            OfferId: input.OfferId,
            CallerUserId: callerId,
            Notes: input.Notes);

        var result = await offerService.AcceptOfferAsync(request, ct);
        if (!result.Success)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Failed to accept job offer.")
                .SetCode(result.ErrorCode ?? "MUTATION_FAILED")
                .Build());
        }

        return MapOffer(result.Offer!);
    }

    public async Task<CandidateJobOfferType> DeclineJobOffer(
        DeclineJobOfferInput input,
        [Service] IJobOfferLifecycleService offerService,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken ct = default)
    {
        if (input == null)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("Input is required.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        var callerId = RecruitingCrmQueries.ResolveCallerUserId(httpContextAccessor) ?? Guid.Empty;

        var request = new DeclineJobOfferRequest(
            OrganisationId: input.OrganisationId,
            OfferId: input.OfferId,
            CallerUserId: callerId,
            Reason: input.Reason);

        var result = await offerService.DeclineOfferAsync(request, ct);
        if (!result.Success)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Failed to decline job offer.")
                .SetCode(result.ErrorCode ?? "MUTATION_FAILED")
                .Build());
        }

        return MapOffer(result.Offer!);
    }

    private static CandidateJobOfferType MapOffer(JobOfferDto dto) =>
        new(
            dto.Id,
            dto.ApplicationId,
            dto.OrganisationId,
            dto.CreatedByUserAccountId,
            dto.Status,
            dto.OfferedCompensationJson,
            dto.ProposedStartDate,
            dto.ExpiresAt,
            dto.SentAt,
            dto.RespondedAt,
            dto.Notes,
            dto.CreatedAt,
            dto.UpdatedAt);
}

