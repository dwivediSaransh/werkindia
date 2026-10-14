using System;
using System.Collections.Generic;

namespace IndiaWorks.Application.Features.E07.Implement
{
    /// <summary>
    /// Result of evaluating candidate-to-job eligibility.
    /// </summary>
    public sealed class CandidateJobEligibilityResult
    {
        public bool IsSuccess { get; }
        public string? ErrorCode { get; }
        public string? ErrorMessage { get; }
        public bool IsEligible { get; }
        public IReadOnlyList<string> HardGateFailures { get; }
        public IReadOnlyList<string> Warnings { get; }
        public IReadOnlyList<string> MissingFields { get; }

        private CandidateJobEligibilityResult(
            bool isSuccess,
            string? errorCode,
            string? errorMessage,
            bool isEligible,
            IReadOnlyList<string> hardGateFailures,
            IReadOnlyList<string> warnings,
            IReadOnlyList<string> missingFields)
        {
            IsSuccess = isSuccess;
            ErrorCode = errorCode;
            ErrorMessage = errorMessage;
            IsEligible = isEligible;
            HardGateFailures = hardGateFailures;
            Warnings = warnings;
            MissingFields = missingFields;
        }

        /// <summary>
        /// Creates a successful eligibility result.
        /// </summary>
        /// <param name="isEligible">Whether the candidate is eligible for the job.</param>
        /// <param name="hardGateFailures">List of hard gate failures (if any).</param>
        /// <param name="warnings">List of warnings (if any).</param>
        /// <param name="missingFields">List of missing fields (if any).</param>
        /// <returns>A successful eligibility result.</returns>
        public static CandidateJobEligibilityResult Success(
            bool isEligible,
            IReadOnlyList<string> hardGateFailures,
            IReadOnlyList<string> warnings,
            IReadOnlyList<string> missingFields)
        {
            return new CandidateJobEligibilityResult(
                true,
                null,
                null,
                isEligible,
                hardGateFailures,
                warnings,
                missingFields);
        }

        /// <summary>
        /// Creates a failed eligibility result due to an error in the evaluation process.
        /// </summary>
        /// <param name="errorCode">Stable machine-readable error code.</param>
        /// <param name="errorMessage">Optional human-readable error message.</param>
        /// <returns>A failed eligibility result.</returns>
        public static CandidateJobEligibilityResult Fail(string errorCode, string? errorMessage = null)
        {
            return new CandidateJobEligibilityResult(
                false,
                errorCode,
                errorMessage,
                false,
                Array.Empty<string>(),
                Array.Empty<string>(),
                Array.Empty<string>());
        }
    }
}