using System;
using IndiaWorks.Domain.E01;

namespace IndiaWorks.Domain.E10;

/// <summary>
/// Association linking a candidate relationship to an organisation-owned tag.
/// Invariant: Composite primary key (EmployerCandidateRelationshipId, EmployerCandidateTagId).
/// </summary>
public sealed class EmployerCandidateTagAssignment
{
    public Guid EmployerCandidateRelationshipId { get; private set; }
    public Guid EmployerCandidateTagId { get; private set; }
    public Guid AssignedByUserAccountId { get; private set; }
    public DateTime AssignedAt { get; private set; }

    // Navigations
    public EmployerCandidateRelationship? Relationship { get; private set; }
    public EmployerCandidateTag? Tag { get; private set; }
    public UserAccount? AssignedByUserAccount { get; private set; }

    private EmployerCandidateTagAssignment() { }

    public static EmployerCandidateTagAssignment Create(
        Guid relationshipId,
        Guid tagId,
        Guid assignedByUserAccountId,
        DateTime? assignedAt = null)
    {
        if (relationshipId == Guid.Empty)
            throw new ArgumentException("EmployerCandidateRelationshipId cannot be empty.", nameof(relationshipId));
        if (tagId == Guid.Empty)
            throw new ArgumentException("EmployerCandidateTagId cannot be empty.", nameof(tagId));
        if (assignedByUserAccountId == Guid.Empty)
            throw new ArgumentException("AssignedByUserAccountId cannot be empty.", nameof(assignedByUserAccountId));

        return new EmployerCandidateTagAssignment
        {
            EmployerCandidateRelationshipId = relationshipId,
            EmployerCandidateTagId = tagId,
            AssignedByUserAccountId = assignedByUserAccountId,
            AssignedAt = assignedAt ?? DateTime.UtcNow
        };
    }
}
