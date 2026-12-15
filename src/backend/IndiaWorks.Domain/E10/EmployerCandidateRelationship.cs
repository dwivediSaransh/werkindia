using System;
using System.Collections.Generic;
using IndiaWorks.Domain.E01;
using IndiaWorks.Domain.E02;
using IndiaWorks.Domain.E06;

namespace IndiaWorks.Domain.E10;

/// <summary>
/// Unique durable relationship aggregate between an Employer Organisation and a Candidate Profile.
/// Tracks talent pool stage, acquisition source, account owner, interaction timestamps, and contact policy flags.
/// Links to related job postings, recruiter notes, and organisation-owned tags.
/// </summary>
public sealed class EmployerCandidateRelationship
{
    private readonly List<EmployerCandidateRelationshipJob> _linkedJobs = new();
    private readonly List<EmployerCandidateNote> _notes = new();
    private readonly List<EmployerCandidateTagAssignment> _tagAssignments = new();

    public Guid Id { get; private set; }
    public Guid OrganisationId { get; private set; }
    public Guid CandidateProfileId { get; private set; }
    public string Stage { get; private set; } = RelationshipStage.New;
    public string? Source { get; private set; }
    public Guid? OwnerUserAccountId { get; private set; }
    public DateTime FirstInteractionAt { get; private set; }
    public DateTime LastInteractionAt { get; private set; }
    public bool DoNotContact { get; private set; }
    public DateTime? BlockedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public byte[]? RowVersion { get; private set; }

    // Navigations
    public Organisation? Organisation { get; private set; }
    public CandidateProfile? CandidateProfile { get; private set; }
    public UserAccount? OwnerUserAccount { get; private set; }
    public IReadOnlyCollection<EmployerCandidateRelationshipJob> LinkedJobs => _linkedJobs.AsReadOnly();
    public IReadOnlyCollection<EmployerCandidateNote> Notes => _notes.AsReadOnly();
    public IReadOnlyCollection<EmployerCandidateTagAssignment> TagAssignments => _tagAssignments.AsReadOnly();

    private EmployerCandidateRelationship() { }

    public static EmployerCandidateRelationship Create(
        Guid organisationId,
        Guid candidateProfileId,
        string stage = RelationshipStage.New,
        string? source = RelationshipSource.Application,
        Guid? ownerUserAccountId = null,
        DateTime? interactionTime = null)
    {
        if (organisationId == Guid.Empty)
            throw new ArgumentException("OrganisationId cannot be empty.", nameof(organisationId));
        if (candidateProfileId == Guid.Empty)
            throw new ArgumentException("CandidateProfileId cannot be empty.", nameof(candidateProfileId));

        if (!RelationshipStage.IsValid(stage))
            throw new ArgumentException($"Invalid relationship stage: {stage}", nameof(stage));

        if (source != null && !RelationshipSource.IsValid(source))
            throw new ArgumentException($"Invalid relationship source: {source}", nameof(source));

        var now = interactionTime ?? DateTime.UtcNow;

        return new EmployerCandidateRelationship
        {
            Id = Guid.NewGuid(),
            OrganisationId = organisationId,
            CandidateProfileId = candidateProfileId,
            Stage = stage.ToUpperInvariant(),
            Source = source?.ToUpperInvariant(),
            OwnerUserAccountId = ownerUserAccountId,
            FirstInteractionAt = now,
            LastInteractionAt = now,
            DoNotContact = false,
            BlockedAt = null,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void UpdateStage(string stage, DateTime? atUtc = null)
    {
        if (!RelationshipStage.IsValid(stage))
            throw new ArgumentException($"Invalid relationship stage: {stage}", nameof(stage));

        Stage = stage.ToUpperInvariant();
        RecordInteraction(atUtc);
    }

    public void AssignOwner(Guid? ownerUserAccountId)
    {
        OwnerUserAccountId = ownerUserAccountId;
        UpdatedAt = DateTime.UtcNow;
    }

    public void RecordInteraction(DateTime? atUtc = null)
    {
        var now = atUtc ?? DateTime.UtcNow;
        if (now > LastInteractionAt)
        {
            LastInteractionAt = now;
        }
        UpdatedAt = now;
    }

    public void SetDoNotContact(bool doNotContact)
    {
        DoNotContact = doNotContact;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Block(DateTime? blockedAt = null)
    {
        var now = blockedAt ?? DateTime.UtcNow;
        BlockedAt = now;
        DoNotContact = true;
        UpdatedAt = now;
    }

    public void Unblock()
    {
        BlockedAt = null;
        UpdatedAt = DateTime.UtcNow;
    }

    public EmployerCandidateRelationshipJob LinkJob(Guid jobPostingId, Guid? candidateApplicationId = null, DateTime? linkedAt = null)
    {
        var existing = _linkedJobs.Find(j => j.JobPostingId == jobPostingId);
        if (existing != null)
        {
            return existing;
        }

        var now = linkedAt ?? DateTime.UtcNow;
        var jobLink = EmployerCandidateRelationshipJob.Create(Id, jobPostingId, candidateApplicationId, now);
        _linkedJobs.Add(jobLink);
        RecordInteraction(now);
        return jobLink;
    }

    public EmployerCandidateNote AddNote(Guid authorUserAccountId, string note, DateTime? createdAt = null)
    {
        var now = createdAt ?? DateTime.UtcNow;
        var noteEntity = EmployerCandidateNote.Create(Id, authorUserAccountId, note, now);
        _notes.Add(noteEntity);
        RecordInteraction(now);
        return noteEntity;
    }

    public EmployerCandidateTagAssignment AssignTag(Guid tagId, Guid assignedByUserAccountId, DateTime? assignedAt = null)
    {
        var existing = _tagAssignments.Find(t => t.EmployerCandidateTagId == tagId);
        if (existing != null)
        {
            return existing;
        }

        var now = assignedAt ?? DateTime.UtcNow;
        var assignment = EmployerCandidateTagAssignment.Create(Id, tagId, assignedByUserAccountId, now);
        _tagAssignments.Add(assignment);
        RecordInteraction(now);
        return assignment;
    }

    public bool RemoveTag(Guid tagId)
    {
        var index = _tagAssignments.FindIndex(t => t.EmployerCandidateTagId == tagId);
        if (index >= 0)
        {
            _tagAssignments.RemoveAt(index);
            UpdatedAt = DateTime.UtcNow;
            return true;
        }
        return false;
    }
}
