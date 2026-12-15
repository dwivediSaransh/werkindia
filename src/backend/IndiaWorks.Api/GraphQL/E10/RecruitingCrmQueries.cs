using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Types;
using IndiaWorks.Api.GraphQL.E10.Types;
using IndiaWorks.Application.Features.E10.Implement;
using IndiaWorks.Domain.E10;
using IndiaWorks.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace IndiaWorks.Api.GraphQL.E10;

[ExtendObjectType(OperationTypeNames.Query)]
public sealed class RecruitingCrmQueries
{
    public async Task<EmployerCandidateRelationshipType?> EmployerCandidateRelationship(
        Guid organisationId,
        Guid candidateProfileId,
        [Service] IRecruitingRelationshipStageRepository relationshipRepo,
        [Service] IEmployerCandidateNotesRepository notesRepo,
        [Service] IEmployerCandidateTagsRepository tagsRepo,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken ct = default)
    {
        if (organisationId == Guid.Empty)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("OrganisationId cannot be empty.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        if (candidateProfileId == Guid.Empty)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("CandidateProfileId cannot be empty.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        var callerId = ResolveCallerUserId(httpContextAccessor);
        if (callerId.HasValue && callerId.Value != Guid.Empty)
        {
            var isMember = await relationshipRepo.IsUserOrganisationMemberAsync(organisationId, callerId.Value, ct);
            if (!isMember)
            {
                throw new GraphQLException(ErrorBuilder.New()
                    .SetMessage("Caller is not an authorized member of the organisation.")
                    .SetCode("FORBIDDEN")
                    .Build());
            }
        }

        var rel = await relationshipRepo.GetRelationshipAsync(organisationId, candidateProfileId, ct);
        if (rel == null)
        {
            return null;
        }

        return await BuildRelationshipTypeAsync(rel, notesRepo, tagsRepo, ct);
    }

    public async Task<IReadOnlyList<EmployerCandidateRelationshipType>> EmployerCandidateRelationships(
        Guid organisationId,
        Guid? jobPostingId = null,
        IReadOnlyList<string>? stages = null,
        int first = 20,
        string? after = null,
        [Service] AppDbContext db = default!,
        [Service] IRecruitingRelationshipStageRepository relationshipRepo = default!,
        [Service] IEmployerCandidateNotesRepository notesRepo = default!,
        [Service] IEmployerCandidateTagsRepository tagsRepo = default!,
        [Service] IHttpContextAccessor httpContextAccessor = default!,
        CancellationToken ct = default)
    {
        if (organisationId == Guid.Empty)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage("OrganisationId cannot be empty.")
                .SetCode("VALIDATION_FAILED")
                .Build());
        }

        var callerId = ResolveCallerUserId(httpContextAccessor);
        if (callerId.HasValue && callerId.Value != Guid.Empty)
        {
            var isMember = await relationshipRepo.IsUserOrganisationMemberAsync(organisationId, callerId.Value, ct);
            if (!isMember)
            {
                throw new GraphQLException(ErrorBuilder.New()
                    .SetMessage("Caller is not an authorized member of the organisation.")
                    .SetCode("FORBIDDEN")
                    .Build());
            }
        }

        var query = db.EmployerCandidateRelationships
            .AsNoTracking()
            .Include(r => r.LinkedJobs)
            .Include(r => r.TagAssignments)
            .Where(r => r.OrganisationId == organisationId);

        if (jobPostingId.HasValue && jobPostingId.Value != Guid.Empty)
        {
            query = query.Where(r => r.LinkedJobs.Any(j => j.JobPostingId == jobPostingId.Value));
        }

        if (stages != null && stages.Count > 0)
        {
            var upperStages = stages.Select(s => s.ToUpperInvariant()).ToList();
            query = query.Where(r => upperStages.Contains(r.Stage));
        }

        int skip = 0;
        if (!string.IsNullOrWhiteSpace(after) && int.TryParse(after, out var parsedSkip))
        {
            skip = Math.Max(0, parsedSkip);
        }

        var pageSize = Math.Clamp(first, 1, 100);

        var list = await query
            .OrderByDescending(r => r.LastInteractionAt)
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync(ct);

        var results = new List<EmployerCandidateRelationshipType>();
        foreach (var rel in list)
        {
            results.Add(await BuildRelationshipTypeAsync(rel, notesRepo, tagsRepo, ct));
        }

        return results;
    }

    public async Task<IReadOnlyList<EmployerCandidateTagType>> EmployerCandidateTags(
        Guid organisationId,
        [Service] IEmployerCandidateTagsService tagsService,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken ct = default)
    {
        var callerId = ResolveCallerUserId(httpContextAccessor);
        var result = await tagsService.ListTagsAsync(new ListEmployerCandidateTagsRequest(organisationId, callerId), ct);

        if (!result.IsSuccess)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Failed to query tags.")
                .SetCode(result.ErrorCode ?? "QUERY_FAILED")
                .Build());
        }

        return result.Tags.Select(t => new EmployerCandidateTagType(t.Id, t.OrganisationId, t.Name, t.CreatedAt)).ToList();
    }

    public async Task<IReadOnlyList<EmployerCandidateNoteType>> EmployerCandidateNotes(
        Guid relationshipId,
        [Service] IEmployerCandidateNotesService notesService,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken ct = default)
    {
        var callerId = ResolveCallerUserId(httpContextAccessor) ?? Guid.Empty;
        var result = await notesService.ListNotesAsync(new ListEmployerCandidateNotesRequest(relationshipId, callerId), ct);

        if (!result.IsSuccess)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Failed to query notes.")
                .SetCode(result.ErrorCode ?? "QUERY_FAILED")
                .Build());
        }

        return result.Notes.Select(n => new EmployerCandidateNoteType(n.Id, n.RelationshipId, n.Note, n.AuthorUserAccountId, n.CreatedAt)).ToList();
    }

    internal static async Task<EmployerCandidateRelationshipType> BuildRelationshipTypeAsync(
        EmployerCandidateRelationship rel,
        IEmployerCandidateNotesRepository notesRepo,
        IEmployerCandidateTagsRepository tagsRepo,
        CancellationToken ct)
    {
        var rawNotes = await notesRepo.GetNotesAsync(rel.Id, ct);
        var notes = rawNotes.Select(n => new EmployerCandidateNoteType(
            n.Id,
            n.EmployerCandidateRelationshipId,
            n.Note,
            n.AuthorUserAccountId,
            n.CreatedAt)).ToList();

        var tags = new List<EmployerCandidateTagType>();
        foreach (var assignment in rel.TagAssignments)
        {
            var tag = await tagsRepo.GetTagByIdAsync(assignment.EmployerCandidateTagId, ct);
            if (tag != null)
            {
                tags.Add(new EmployerCandidateTagType(tag.Id, tag.OrganisationId, tag.Name, tag.CreatedAt));
            }
        }

        var linkedJobIds = rel.LinkedJobs.Select(j => j.JobPostingId).Distinct().ToList();

        return new EmployerCandidateRelationshipType(
            rel.Id,
            rel.OrganisationId,
            rel.CandidateProfileId,
            rel.Stage,
            rel.Source,
            rel.OwnerUserAccountId,
            rel.FirstInteractionAt,
            rel.LastInteractionAt,
            rel.DoNotContact,
            notes,
            tags,
            linkedJobIds);
    }

    public async Task<IReadOnlyList<CandidateInterviewType>> Interviews(
        Guid organisationId,
        Guid applicationId,
        [Service] IInterviewSchedulingService interviewService,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken ct = default)
    {
        var callerId = ResolveCallerUserId(httpContextAccessor);
        var result = await interviewService.GetInterviewsByApplicationAsync(organisationId, applicationId, callerId, ct);
        if (!result.Success)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Failed to fetch interviews.")
                .SetCode(result.ErrorCode ?? "QUERY_FAILED")
                .Build());
        }

        return result.Interviews.Select(i => new CandidateInterviewType(
            i.Id,
            i.ApplicationId,
            i.OrganisationId,
            i.InterviewType,
            i.ScheduledStartAt,
            i.ScheduledEndAt,
            i.TimeZoneId,
            i.LocationText,
            i.Status,
            i.Outcome,
            i.Notes,
            i.CreatedAt,
            i.UpdatedAt)).ToList();
    }

    public async Task<IReadOnlyList<CandidateJobOfferType>> JobOffers(
        Guid organisationId,
        Guid applicationId,
        [Service] IJobOfferLifecycleService offerService,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken ct = default)
    {
        var callerId = ResolveCallerUserId(httpContextAccessor) ?? Guid.Empty;
        var result = await offerService.GetOffersByApplicationIdAsync(organisationId, applicationId, callerId, ct);
        if (!result.Success)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Failed to fetch job offers.")
                .SetCode(result.ErrorCode ?? "QUERY_FAILED")
                .Build());
        }

        return result.Offers.Select(o => new CandidateJobOfferType(
            o.Id,
            o.ApplicationId,
            o.OrganisationId,
            o.CreatedByUserAccountId,
            o.Status,
            o.OfferedCompensationJson,
            o.ProposedStartDate,
            o.ExpiresAt,
            o.SentAt,
            o.RespondedAt,
            o.Notes,
            o.CreatedAt,
            o.UpdatedAt)).ToList();
    }

    public async Task<CandidateJobOfferType> JobOffer(
        Guid organisationId,
        Guid offerId,
        [Service] IJobOfferLifecycleService offerService,
        [Service] IHttpContextAccessor httpContextAccessor,
        CancellationToken ct = default)
    {
        var callerId = ResolveCallerUserId(httpContextAccessor) ?? Guid.Empty;
        var result = await offerService.GetOfferByIdAsync(organisationId, offerId, callerId, ct);
        if (!result.Success)
        {
            throw new GraphQLException(ErrorBuilder.New()
                .SetMessage(result.ErrorMessage ?? "Failed to fetch job offer.")
                .SetCode(result.ErrorCode ?? "QUERY_FAILED")
                .Build());
        }

        var o = result.Offer!;
        return new CandidateJobOfferType(
            o.Id,
            o.ApplicationId,
            o.OrganisationId,
            o.CreatedByUserAccountId,
            o.Status,
            o.OfferedCompensationJson,
            o.ProposedStartDate,
            o.ExpiresAt,
            o.SentAt,
            o.RespondedAt,
            o.Notes,
            o.CreatedAt,
            o.UpdatedAt);
    }

    internal static Guid? ResolveCallerUserId(IHttpContextAccessor httpContextAccessor)
        => IndiaWorks.Api.Security.AuthenticatedCaller.Require(httpContextAccessor);

}
