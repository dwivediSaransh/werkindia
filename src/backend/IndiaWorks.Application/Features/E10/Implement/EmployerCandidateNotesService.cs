using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E10;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E10.Implement;

public sealed class EmployerCandidateNotesService : IEmployerCandidateNotesService
{
    private readonly IEmployerCandidateNotesRepository _repository;
    private readonly ILogger<EmployerCandidateNotesService> _logger;

    public EmployerCandidateNotesService(
        IEmployerCandidateNotesRepository repository,
        ILogger<EmployerCandidateNotesService> logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<CreateEmployerCandidateNoteResult> CreateNoteAsync(
        CreateEmployerCandidateNoteRequest request,
        CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (string.IsNullOrWhiteSpace(request.Note))
        {
            return CreateEmployerCandidateNoteResult.Fail(
                EmployerCandidateNotesErrorCodes.ValidationFailed,
                "Note content cannot be empty or whitespace.");
        }

        var trimmedNote = request.Note.Trim();
        if (trimmedNote.Length > EmployerCandidateNote.MaxNoteLength)
        {
            return CreateEmployerCandidateNoteResult.Fail(
                EmployerCandidateNotesErrorCodes.ValidationFailed,
                $"Note content exceeds maximum length of {EmployerCandidateNote.MaxNoteLength} characters.");
        }

        if (request.AuthorUserAccountId == Guid.Empty)
        {
            return CreateEmployerCandidateNoteResult.Fail(
                EmployerCandidateNotesErrorCodes.ValidationFailed,
                "AuthorUserAccountId cannot be empty.");
        }

        var relationship = await ResolveRelationshipAsync(
            request.RelationshipId,
            request.OrganisationId,
            request.CandidateProfileId,
            ct);

        if (relationship == null)
        {
            return CreateEmployerCandidateNoteResult.Fail(
                EmployerCandidateNotesErrorCodes.RelationshipNotFound,
                "Employer candidate relationship was not found.");
        }

        if (relationship.BlockedAt.HasValue)
        {
            _logger.LogWarning(
                "Cannot add note to blocked candidate relationship {RelationshipId}.",
                relationship.Id);

            return CreateEmployerCandidateNoteResult.Fail(
                EmployerCandidateNotesErrorCodes.CandidateBlocked,
                "Cannot add note to a blocked candidate relationship.");
        }

        // Author membership check (Candidate has no visibility / non-members forbidden)
        var authorMembership = await _repository.GetMembershipAsync(
            relationship.OrganisationId,
            request.AuthorUserAccountId,
            ct);

        if (authorMembership == null || authorMembership.Status != MembershipStatus.Active || !authorMembership.CanManageJobs())
        {
            _logger.LogWarning(
                "Forbidden: Author {AuthorId} lacks recruiter permissions in organisation {OrganisationId}.",
                request.AuthorUserAccountId,
                relationship.OrganisationId);

            return CreateEmployerCandidateNoteResult.Fail(
                EmployerCandidateNotesErrorCodes.Forbidden,
                "Author must be an active recruiter, admin, or owner in the organisation.");
        }

        var note = relationship.AddNote(request.AuthorUserAccountId, trimmedNote);

        await _repository.SaveNoteAsync(relationship, note, ct);

        _logger.LogInformation(
            "Created immutable candidate note {NoteId} by author {AuthorId} on relationship {RelationshipId}.",
            note.Id,
            request.AuthorUserAccountId,
            relationship.Id);

        return CreateEmployerCandidateNoteResult.Success(new EmployerCandidateNoteDto(
            note.Id,
            note.EmployerCandidateRelationshipId,
            note.AuthorUserAccountId,
            note.Note,
            note.CreatedAt));
    }

    public async Task<ListEmployerCandidateNotesResult> ListNotesAsync(
        ListEmployerCandidateNotesRequest request,
        CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.CallerUserId == Guid.Empty)
        {
            return ListEmployerCandidateNotesResult.Fail(
                EmployerCandidateNotesErrorCodes.ValidationFailed,
                "CallerUserId cannot be empty.");
        }

        var relationship = await ResolveRelationshipAsync(
            request.RelationshipId,
            request.OrganisationId,
            request.CandidateProfileId,
            ct);

        if (relationship == null)
        {
            return ListEmployerCandidateNotesResult.Fail(
                EmployerCandidateNotesErrorCodes.RelationshipNotFound,
                "Employer candidate relationship was not found.");
        }

        // Caller authorization check: internal recruiter only, candidate has NO visibility
        var callerMembership = await _repository.GetMembershipAsync(
            relationship.OrganisationId,
            request.CallerUserId,
            ct);

        if (callerMembership == null || callerMembership.Status != MembershipStatus.Active || !callerMembership.CanManageJobs())
        {
            _logger.LogWarning(
                "Forbidden: Caller {CallerId} has no recruiter access to notes in organisation {OrganisationId}.",
                request.CallerUserId,
                relationship.OrganisationId);

            return ListEmployerCandidateNotesResult.Fail(
                EmployerCandidateNotesErrorCodes.Forbidden,
                "Caller does not have permission to view internal employer candidate notes.");
        }

        var notes = await _repository.GetNotesAsync(relationship.Id, ct);

        var dtoList = notes
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new EmployerCandidateNoteDto(
                n.Id,
                n.EmployerCandidateRelationshipId,
                n.AuthorUserAccountId,
                n.Note,
                n.CreatedAt))
            .ToList();

        return ListEmployerCandidateNotesResult.Success(dtoList);
    }

    private async Task<EmployerCandidateRelationship?> ResolveRelationshipAsync(
        Guid? relationshipId,
        Guid? organisationId,
        Guid? candidateProfileId,
        CancellationToken ct)
    {
        if (relationshipId.HasValue && relationshipId.Value != Guid.Empty)
        {
            return await _repository.GetRelationshipByIdAsync(relationshipId.Value, ct);
        }

        if (organisationId.HasValue && organisationId.Value != Guid.Empty &&
            candidateProfileId.HasValue && candidateProfileId.Value != Guid.Empty)
        {
            return await _repository.GetRelationshipAsync(organisationId.Value, candidateProfileId.Value, ct);
        }

        return null;
    }
}
