using System;
using IndiaWorks.Domain.E07;

namespace IndiaWorks.Application.Features.E07.Implement
{
    /// <summary>
    /// Request to calculate candidate-to-job relevance score with explanation codes.
    /// </summary>
    public sealed class JobRelevanceScoringRequest
    {
        public Guid CandidateProfileId { get; }
        public JobSearchProjection JobProjection { get; }
        public DateTime? AsOfUtc { get; }

        public JobRelevanceScoringRequest(
            Guid candidateProfileId,
            JobSearchProjection jobProjection,
            DateTime? asOfUtc = null)
        {
            if (candidateProfileId == Guid.Empty)
                throw new ArgumentException("CandidateProfileId must not be empty.", nameof(candidateProfileId));

            CandidateProfileId = candidateProfileId;
            JobProjection = jobProjection ?? throw new ArgumentNullException(nameof(jobProjection));
            AsOfUtc = asOfUtc;
        }
    }
}
