using System;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E08;

namespace IndiaWorks.Domain.E10;

/// <summary>
/// Association linking an EmployerCandidateRelationship to a specific JobPosting (and optional CandidateApplication).
/// Invariant: Composite primary key (EmployerCandidateRelationshipId, JobPostingId).
/// </summary>
public sealed class EmployerCandidateRelationshipJob
{
    public Guid EmployerCandidateRelationshipId { get; private set; }
    public Guid JobPostingId { get; private set; }
    public Guid? CandidateApplicationId { get; private set; }
    public DateTime LinkedAt { get; private set; }

    // Navigations
    public EmployerCandidateRelationship? Relationship { get; private set; }
    public JobPosting? JobPosting { get; private set; }
    public CandidateApplication? CandidateApplication { get; private set; }

    private EmployerCandidateRelationshipJob() { }

    public static EmployerCandidateRelationshipJob Create(
        Guid relationshipId,
        Guid jobPostingId,
        Guid? candidateApplicationId = null,
        DateTime? linkedAt = null)
    {
        if (relationshipId == Guid.Empty)
            throw new ArgumentException("EmployerCandidateRelationshipId cannot be empty.", nameof(relationshipId));
        if (jobPostingId == Guid.Empty)
            throw new ArgumentException("JobPostingId cannot be empty.", nameof(jobPostingId));

        return new EmployerCandidateRelationshipJob
        {
            EmployerCandidateRelationshipId = relationshipId,
            JobPostingId = jobPostingId,
            CandidateApplicationId = candidateApplicationId == Guid.Empty ? null : candidateApplicationId,
            LinkedAt = linkedAt ?? DateTime.UtcNow
        };
    }
}
