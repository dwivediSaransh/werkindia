using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Application.Features.E05.Implement;

namespace IndiaWorks.Application.Features.E07.Implement
{
    public sealed class CandidateJobEligibilityService
    {
        private readonly ICandidateProfileRepository _candidateProfileRepository;
        private readonly ICandidateCredentialRepository _candidateCredentialRepository;
        private readonly ICandidateEducationRepository _candidateEducationRepository;
        private readonly ICandidateSkillRepository _candidateSkillRepository;
        private readonly ICandidateLanguageRepository _candidateLanguageRepository;
        private readonly IJobPostingRepository _jobPostingRepository;

        public CandidateJobEligibilityService(
            ICandidateProfileRepository candidateProfileRepository,
            ICandidateCredentialRepository candidateCredentialRepository,
            ICandidateEducationRepository candidateEducationRepository,
            ICandidateSkillRepository candidateSkillRepository,
            ICandidateLanguageRepository candidateLanguageRepository,
            IJobPostingRepository jobPostingRepository)
        {
            _candidateProfileRepository = candidateProfileRepository ?? throw new ArgumentNullException(nameof(candidateProfileRepository));
            _candidateCredentialRepository = candidateCredentialRepository ?? throw new ArgumentNullException(nameof(candidateCredentialRepository));
            _candidateEducationRepository = candidateEducationRepository ?? throw new ArgumentNullException(nameof(candidateEducationRepository));
            _candidateSkillRepository = candidateSkillRepository ?? throw new ArgumentNullException(nameof(candidateSkillRepository));
            _candidateLanguageRepository = candidateLanguageRepository ?? throw new ArgumentNullException(nameof(candidateLanguageRepository));
            _jobPostingRepository = jobPostingRepository ?? throw new ArgumentNullException(nameof(jobPostingRepository));
        }

        public async Task<CandidateJobEligibilityResult> EvaluateAsync(
            CandidateJobEligibilityRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            // Load candidate profile
            var candidateProfile = await _candidateProfileRepository.GetByIdAsync(request.CandidateId, cancellationToken);
            if (candidateProfile == null)
            {
                return CandidateJobEligibilityResult.Fail("CANDIDATE_NOT_FOUND", $"Candidate profile not found for ID: {request.CandidateId}");
            }

            // Load job posting
            var jobPosting = await _jobPostingRepository.GetByIdAsync(request.JobPostingId, cancellationToken);
            if (jobPosting == null)
            {
                return CandidateJobEligibilityResult.Fail("JOB_POSTING_NOT_FOUND", $"Job posting not found for ID: {request.JobPostingId}");
            }

            // Load candidate data
            var credentials = await _candidateCredentialRepository.GetByCandidateProfileIdAsync(request.CandidateId, cancellationToken);
            var educations = await _candidateEducationRepository.GetByCandidateProfileIdAsync(request.CandidateId, cancellationToken);
            var skills = await _candidateSkillRepository.GetByCandidateProfileIdAsync(request.CandidateId, cancellationToken);
            var languages = await _candidateLanguageRepository.GetByCandidateProfileIdAsync(request.CandidateId, cancellationToken);

            // Evaluate eligibility
            var hardGateFailures = new List<string>();
            var warnings = new List<string>();
            var missingFields = new List<string>();

            // Check for missing fields in candidate profile (example: display name)
            if (string.IsNullOrWhiteSpace(candidateProfile.DisplayName))
            {
                missingFields.Add("DisplayName");
            }

            // Evaluate job requirements
            foreach (var requirement in jobPosting.JobCredentialRequirements)
            {
                if (requirement.Level == RequirementLevel.Required)
                {
                    var hasValidCredential = credentials.Any(c =>
                        c.CredentialTypeId == requirement.CredentialTypeId &&
                        !c.IsExpired(DateOnly.FromDateTime(DateTime.UtcNow)));
                    if (!hasValidCredential)
                    {
                        hardGateFailures.Add($"Missing or expired required credential: {requirement.CredentialTypeId}");
                    }
                }
                else if (requirement.Level == RequirementLevel.Preferred)
                {
                    var hasValidCredential = credentials.Any(c =>
                        c.CredentialTypeId == requirement.CredentialTypeId &&
                        !c.IsExpired(DateOnly.FromDateTime(DateTime.UtcNow)));
                    if (!hasValidCredential)
                    {
                        warnings.Add($"Preferred credential missing: {requirement.CredentialTypeId}");
                    }
                }
            }

            // Evaluate education requirements
            foreach (var requirement in jobPosting.JobEducationRequirements)
            {
                if (requirement.Level == RequirementLevel.Required)
                {
                    var hasValidEducation = educations.Any(e =>
                        e.EducationLevelCode == requirement.EducationLevelCode &&
                        (string.IsNullOrWhiteSpace(requirement.CourseCode) || e.CourseCode == requirement.CourseCode));
                    if (!hasValidEducation)
                    {
                        hardGateFailures.Add($"Missing or insufficient education: {requirement.EducationLevelCode}");
                    }
                }
                else if (requirement.Level == RequirementLevel.Preferred)
                {
                    var hasValidEducation = educations.Any(e =>
                        e.EducationLevelCode == requirement.EducationLevelCode &&
                        (string.IsNullOrWhiteSpace(requirement.CourseCode) || e.CourseCode == requirement.CourseCode));
                    if (!hasValidEducation)
                    {
                        warnings.Add($"Preferred education not met: {requirement.EducationLevelCode}");
                    }
                }
            }

            // Evaluate skill requirements
            foreach (var requirement in jobPosting.JobSkillRequirements)
            {
                if (requirement.Level == RequirementLevel.Required)
                {
                    var hasValidSkill = skills.Any(s => s.SkillId == requirement.SkillId);
                    if (!hasValidSkill)
                    {
                        hardGateFailures.Add($"Missing or insufficient skill: {requirement.SkillId}");
                    }
                }
                else if (requirement.Level == RequirementLevel.Preferred)
                {
                    var hasValidSkill = skills.Any(s => s.SkillId == requirement.SkillId);
                    if (!hasValidSkill)
                    {
                        warnings.Add($"Preferred skill not met: {requirement.SkillId}");
                    }
                }
            }

            // Evaluate language requirements
            foreach (var requirement in jobPosting.JobLanguageRequirements)
            {
                if (requirement.Level == RequirementLevel.Required)
                {
                    var hasValidLanguage = languages.Any(l =>
                        l.LanguageCode == requirement.LanguageCode);
                    if (!hasValidLanguage)
                    {
                        hardGateFailures.Add($"Missing or insufficient language: {requirement.LanguageCode}");
                    }
                }
                else if (requirement.Level == RequirementLevel.Preferred)
                {
                    var hasValidLanguage = languages.Any(l =>
                        l.LanguageCode == requirement.LanguageCode);
                    if (!hasValidLanguage)
                    {
                        warnings.Add($"Preferred language not met: {requirement.LanguageCode}");
                    }
                }
            }

            // Determine eligibility
            var isEligible = !hardGateFailures.Any();

            return CandidateJobEligibilityResult.Success(
                isEligible,
                hardGateFailures.AsReadOnly(),
                warnings.AsReadOnly(),
                missingFields.AsReadOnly());
        }
    }
}