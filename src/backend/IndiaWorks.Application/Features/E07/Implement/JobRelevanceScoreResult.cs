using System;
using System.Collections.Generic;

namespace IndiaWorks.Application.Features.E07.Implement
{
    /// <summary>
    /// Result of evaluating candidate-to-job relevance scoring with explanation codes.
    /// </summary>
    public sealed class JobRelevanceScoreResult
    {
        public bool IsSuccess { get; }
        public string? ErrorCode { get; }
        public string? ErrorMessage { get; }
        public decimal Score { get; }
        public IReadOnlyList<string> ExplanationCodes { get; }
        public decimal RoleScore { get; }
        public decimal LocationScore { get; }
        public decimal WorkPreferenceScore { get; }
        public decimal ExperienceScore { get; }
        public decimal PayScore { get; }
        public decimal FreshnessScore { get; }

        private JobRelevanceScoreResult(
            bool isSuccess,
            string? errorCode,
            string? errorMessage,
            decimal score,
            IReadOnlyList<string> explanationCodes,
            decimal roleScore,
            decimal locationScore,
            decimal workPreferenceScore,
            decimal experienceScore,
            decimal payScore,
            decimal freshnessScore)
        {
            IsSuccess = isSuccess;
            ErrorCode = errorCode;
            ErrorMessage = errorMessage;
            Score = score;
            ExplanationCodes = explanationCodes;
            RoleScore = roleScore;
            LocationScore = locationScore;
            WorkPreferenceScore = workPreferenceScore;
            ExperienceScore = experienceScore;
            PayScore = payScore;
            FreshnessScore = freshnessScore;
        }

        public static JobRelevanceScoreResult Success(
            decimal score,
            IReadOnlyList<string> explanationCodes,
            decimal roleScore = 0m,
            decimal locationScore = 0m,
            decimal workPreferenceScore = 0m,
            decimal experienceScore = 0m,
            decimal payScore = 0m,
            decimal freshnessScore = 0m)
        {
            return new JobRelevanceScoreResult(
                true,
                null,
                null,
                Math.Clamp(score, 0m, 100m),
                explanationCodes,
                roleScore,
                locationScore,
                workPreferenceScore,
                experienceScore,
                payScore,
                freshnessScore);
        }

        public static JobRelevanceScoreResult Fail(string errorCode, string? errorMessage = null)
        {
            return new JobRelevanceScoreResult(
                false,
                errorCode,
                errorMessage,
                0m,
                Array.Empty<string>(),
                0m, 0m, 0m, 0m, 0m, 0m);
        }
    }
}
