using System;
using IndiaWorks.Domain.E01;

namespace IndiaWorks.Domain.E10;

/// <summary>
/// Internal recruiter / hiring team note attached to an EmployerCandidateRelationship.
/// Max length: 2000 characters.
/// </summary>
public sealed class EmployerCandidateNote
{
    public const int MaxNoteLength = 2000;

    public Guid Id { get; private set; }
    public Guid EmployerCandidateRelationshipId { get; private set; }
    public Guid AuthorUserAccountId { get; private set; }
    public string Note { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    // Navigations
    public EmployerCandidateRelationship? Relationship { get; private set; }
    public UserAccount? AuthorUserAccount { get; private set; }

    private EmployerCandidateNote() { }

    public static EmployerCandidateNote Create(
        Guid relationshipId,
        Guid authorUserAccountId,
        string note,
        DateTime? createdAt = null)
    {
        if (relationshipId == Guid.Empty)
            throw new ArgumentException("EmployerCandidateRelationshipId cannot be empty.", nameof(relationshipId));
        if (authorUserAccountId == Guid.Empty)
            throw new ArgumentException("AuthorUserAccountId cannot be empty.", nameof(authorUserAccountId));
        if (string.IsNullOrWhiteSpace(note))
            throw new ArgumentException("Note content cannot be empty or whitespace.", nameof(note));

        var trimmed = note.Trim();
        if (trimmed.Length > MaxNoteLength)
            throw new ArgumentException($"Note content exceeds maximum length of {MaxNoteLength} characters.", nameof(note));

        return new EmployerCandidateNote
        {
            Id = Guid.NewGuid(),
            EmployerCandidateRelationshipId = relationshipId,
            AuthorUserAccountId = authorUserAccountId,
            Note = trimmed,
            CreatedAt = createdAt ?? DateTime.UtcNow
        };
    }
}
