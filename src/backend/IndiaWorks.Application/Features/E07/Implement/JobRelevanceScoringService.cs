using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;

namespace IndiaWorks.Application.Features.E07.Implement
{
    /// <summary>
    /// Evaluates baseline candidate-to-job relevance scoring with explanation codes.
    /// Evaluates role, location, work preference, experience, pay, and freshness.
    /// Missing candidate data produces informative explanation codes but never hard-hides the job.
    /// </summary>
    public sealed class JobRelevanceScoringService
    {
        private readonly ICandidateProfileRepository _candidateProfileRepository;
        private readonly ICandidateOccupationRepository _candidateOccupationRepository;
        private readonly ICandidateWorkPreferenceRepository _candidateWorkPreferenceRepository;
        private readonly ICandidateLocationPreferenceRepository _candidateLocationPreferenceRepository;

        public JobRelevanceScoringService(
            ICandidateProfileRepository candidateProfileRepository,
            ICandidateOccupationRepository candidateOccupationRepository,
            ICandidateWorkPreferenceRepository candidateWorkPreferenceRepository,
            ICandidateLocationPreferenceRepository candidateLocationPreferenceRepository)
        {
            _candidateProfileRepository = candidateProfileRepository ?? throw new ArgumentNullException(nameof(candidateProfileRepository));
            _candidateOccupationRepository = candidateOccupationRepository ?? throw new ArgumentNullException(nameof(candidateOccupationRepository));
            _candidateWorkPreferenceRepository = candidateWorkPreferenceRepository ?? throw new ArgumentNullException(nameof(candidateWorkPreferenceRepository));
            _candidateLocationPreferenceRepository = candidateLocationPreferenceRepository ?? throw new ArgumentNullException(nameof(candidateLocationPreferenceRepository));
        }

        public static Guid CreateGuidFromId(long id)
        {
            byte[] bytes = new byte[16];
            Buffer.BlockCopy(BitConverter.GetBytes(id), 0, bytes, 0, 8);
            return new Guid(bytes);
        }

        public async Task<JobRelevanceScoreResult> ScoreAsync(
            JobRelevanceScoringRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            // Verify candidate profile exists
            var candidateProfile = await _candidateProfileRepository.GetByIdAsync(request.CandidateProfileId, cancellationToken);
            if (candidateProfile == null)
            {
                return JobRelevanceScoreResult.Fail("CANDIDATE_NOT_FOUND", $"Candidate profile not found for ID: {request.CandidateProfileId}");
            }

            var job = request.JobProjection;
            var now = request.AsOfUtc ?? DateTime.UtcNow;

            // Load candidate profile relationships
            var occupations = await _candidateOccupationRepository.GetByCandidateProfileIdAsync(request.CandidateProfileId, cancellationToken)
                              ?? Array.Empty<CandidateOccupation>();
            var workPreference = await _candidateWorkPreferenceRepository.GetByCandidateProfileIdAsync(request.CandidateProfileId, cancellationToken);
            var locationPreferences = await _candidateLocationPreferenceRepository.GetByCandidateProfileIdAsync(request.CandidateProfileId, cancellationToken)
                                       ?? Array.Empty<CandidateLocationPreference>();

            var explanationCodes = new List<string>();

            // 1. Role Score (max 30 pts)
            decimal roleScore = 0m;
            if (occupations.Count == 0)
            {
                explanationCodes.Add("ROLE_DATA_MISSING");
            }
            else
            {
                var roleMatched = false;
                if (job.RoleId.HasValue)
                {
                    var occupation = occupations.FirstOrDefault(o => CreateGuidFromId(o.RoleId) == job.RoleId.Value);
                    if (occupation != null)
                    {
                        roleMatched = true;
                        if (job.SpecialisationId.HasValue && occupation.SpecialisationId.HasValue && CreateGuidFromId(occupation.SpecialisationId.Value) == job.SpecialisationId.Value)
                        {
                            roleScore = 30m;
                            explanationCodes.Add("ROLE_SPECIALISATION_MATCH");
                        }
                        else
                        {
                            roleScore = 25m;
                            explanationCodes.Add("ROLE_MATCH");
                        }
                    }
                }

                if (!roleMatched)
                {
                    if (occupations.Any(o => o.IsPrimary))
                    {
                        roleScore = 5m;
                        explanationCodes.Add("ROLE_ADJACENT");
                    }
                    else
                    {
                        roleScore = 0m;
                        explanationCodes.Add("ROLE_MISMATCH");
                    }
                }
            }

            // 2. Location Score (max 20 pts)
            decimal locationScore = 0m;
            if (job.WorkMode == Domain.E06.WorkMode.Remote)
            {
                locationScore = 20m;
                explanationCodes.Add("REMOTE_ELIGIBLE");
            }
            else
            {
                var matchedLoc = locationPreferences.FirstOrDefault(l =>
                    job.PrimaryGeographyId.HasValue && l.GeographyId == job.PrimaryGeographyId.Value);

                if (matchedLoc != null)
                {
                    locationScore = 20m;
                    explanationCodes.Add("LOCATION_MATCH");
                }
                else if (locationPreferences.Any(l => l.WillingToRelocateHere == true) || workPreference?.WillingToRelocate == true)
                {
                    locationScore = 12m;
                    explanationCodes.Add("LOCATION_RELOCATION_POSSIBLE");
                }
                else if (locationPreferences.Count == 0)
                {
                    locationScore = 0m;
                    explanationCodes.Add("LOCATION_DATA_MISSING");
                }
                else
                {
                    locationScore = 0m;
                    explanationCodes.Add("LOCATION_MISMATCH");
                }
            }

            // 3. Work Preference Score (max 15 pts)
            decimal workPrefScore = 0m;
            if (workPreference == null || (workPreference.PreferredWorkModes.Count == 0 && workPreference.PreferredEngagementModes.Count == 0))
            {
                explanationCodes.Add("WORK_PREFERENCE_DATA_MISSING");
            }
            else
            {
                var workModeMatch = workPreference.PreferredWorkModes.Count == 0 || workPreference.PreferredWorkModes.Contains(job.WorkMode);
                var engagementMatch = workPreference.PreferredEngagementModes.Count == 0 || workPreference.PreferredEngagementModes.Contains(job.EngagementMode);

                if (workModeMatch && engagementMatch)
                {
                    workPrefScore = 15m;
                    explanationCodes.Add("WORK_PREFERENCE_MATCH");
                }
                else if (workModeMatch || engagementMatch)
                {
                    workPrefScore = 8m;
                    explanationCodes.Add("WORK_PREFERENCE_PARTIAL_MATCH");
                }
                else
                {
                    workPrefScore = 0m;
                    explanationCodes.Add("WORK_PREFERENCE_MISMATCH");
                }
            }

            // 4. Experience Score (max 15 pts)
            decimal experienceScore = 0m;
            if (occupations.Count == 0)
            {
                explanationCodes.Add("EXPERIENCE_DATA_MISSING");
            }
            else
            {
                var candidateExpMonths = occupations.Max(o => o.ExperienceMonths);

                if (job.FresherFriendly && candidateExpMonths == 0)
                {
                    experienceScore = 15m;
                    explanationCodes.Add("FRESHER_FRIENDLY_MATCH");
                }
                else if (job.MinExperienceMonths.HasValue && candidateExpMonths >= job.MinExperienceMonths.Value)
                {
                    if (job.MaxExperienceMonths.HasValue && candidateExpMonths <= job.MaxExperienceMonths.Value)
                    {
                        experienceScore = 15m;
                        explanationCodes.Add("EXPERIENCE_MATCH");
                    }
                    else
                    {
                        experienceScore = 12m;
                        explanationCodes.Add("EXPERIENCE_SUFFICIENT");
                    }
                }
                else if (!job.MinExperienceMonths.HasValue)
                {
                    experienceScore = 15m;
                    explanationCodes.Add("EXPERIENCE_UNSPECIFIED");
                }
                else
                {
                    experienceScore = 0m;
                    explanationCodes.Add("EXPERIENCE_BELOW_MINIMUM");
                }
            }

            // 5. Pay Score (max 10 pts)
            decimal payScore = 0m;
            if (workPreference == null || (!workPreference.ExpectedMonthlyMin.HasValue && !workPreference.ExpectedMonthlyMax.HasValue))
            {
                explanationCodes.Add("PAY_DATA_MISSING");
            }
            else if (!job.MinSalary.HasValue && !job.MaxSalary.HasValue)
            {
                payScore = 5m;
                explanationCodes.Add("PAY_UNSPECIFIED");
            }
            else
            {
                var candMin = workPreference.ExpectedMonthlyMin ?? 0m;
                var jobMax = job.MaxSalary ?? job.MinSalary ?? 0m;

                if (jobMax >= candMin)
                {
                    payScore = 10m;
                    explanationCodes.Add("PAY_MATCH");
                }
                else
                {
                    payScore = 0m;
                    explanationCodes.Add("PAY_BELOW_EXPECTATION");
                }
            }

            // 6. Freshness Score (max 10 pts)
            decimal freshnessScore = 0m;
            if (job.PostedAt.HasValue)
            {
                var ageDays = (now - job.PostedAt.Value).TotalDays;
                if (ageDays < 0) ageDays = 0;

                if (ageDays <= 7)
                {
                    freshnessScore = 10m;
                    explanationCodes.Add("FRESHNESS_HIGH");
                }
                else if (ageDays <= 14)
                {
                    freshnessScore = 6m;
                    explanationCodes.Add("FRESHNESS_MEDIUM");
                }
                else if (ageDays <= 30)
                {
                    freshnessScore = 3m;
                    explanationCodes.Add("FRESHNESS_LOW");
                }
                else
                {
                    freshnessScore = 0m;
                    explanationCodes.Add("FRESHNESS_STALE");
                }
            }
            else
            {
                freshnessScore = 0m;
                explanationCodes.Add("FRESHNESS_UNKNOWN");
            }

            var totalScore = roleScore + locationScore + workPrefScore + experienceScore + payScore + freshnessScore;

            return JobRelevanceScoreResult.Success(
                score: totalScore,
                explanationCodes: explanationCodes.AsReadOnly(),
                roleScore: roleScore,
                locationScore: locationScore,
                workPreferenceScore: workPrefScore,
                experienceScore: experienceScore,
                payScore: payScore,
                freshnessScore: freshnessScore);
        }
    }
}
