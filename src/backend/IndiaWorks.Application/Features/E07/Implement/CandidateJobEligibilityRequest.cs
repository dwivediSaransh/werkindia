using System;

namespace IndiaWorks.Application.Features.E07.Implement
{
    /// <summary>
    /// Request to evaluate candidate-to-job eligibility.
    /// </summary>
    public sealed class CandidateJobEligibilityRequest
    {
        public Guid CandidateId { get; init; }
        public Guid JobPostingId { get; init; }

        public CandidateJobEligibilityRequest(Guid candidateId, Guid jobPostingId)
        {
            CandidateId = candidateId;
            JobPostingId = jobPostingId;
        }
    }
}