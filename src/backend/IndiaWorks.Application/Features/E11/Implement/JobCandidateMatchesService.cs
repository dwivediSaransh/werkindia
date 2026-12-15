using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E02.Implement;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E11;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E11.Implement;

/// <summary>
/// Evaluates job requirements to generate prefilled candidate searches and structured match explanations.
/// </summary>
public sealed class JobCandidateMatchesService(
    IJobPostingRepository jobPostingRepository,
    CandidateSearchService candidateSearchService,
    IOrganisationRepository organisationRepository,
    ILogger<JobCandidateMatchesService>? logger = null)
{
    public async Task<JobCandidateMatchesResult> GetMatchesAsync(
        JobCandidateMatchesRequest request,
        CancellationToken cancellationToken = default)
    {
        logger?.LogInformation(
            "Evaluating jobCandidateMatches for Organisation {OrgId}, JobPosting {JobId}",
            request.OrganisationId,
            request.JobPostingId);

        // 1. Validation
        if (request.OrganisationId == Guid.Empty)
        {
            return JobCandidateMatchesResult.Failure(
                CandidateSearchErrorCodes.ValidationFailed,
                "OrganisationId must not be empty.");
        }

        if (request.UserAccountId == Guid.Empty)
        {
            return JobCandidateMatchesResult.Failure(
                CandidateSearchErrorCodes.ValidationFailed,
                "UserAccountId must not be empty.");
        }

        if (request.JobPostingId == Guid.Empty)
        {
            return JobCandidateMatchesResult.Failure(
                CandidateSearchErrorCodes.ValidationFailed,
                "JobPostingId must not be empty.");
        }

        if (request.First <= 0)
        {
            return JobCandidateMatchesResult.Failure(
                CandidateSearchErrorCodes.InvalidFilter,
                "First must be greater than zero.");
        }

        // 2. Authorize organisation membership
        var isMember = await organisationRepository.IsUserOrganisationMemberAsync(
            request.OrganisationId,
            request.UserAccountId,
            cancellationToken);

        if (!isMember)
        {
            return JobCandidateMatchesResult.Failure(
                CandidateSearchErrorCodes.Forbidden,
                "User is not an authorized member of the organisation.");
        }

        // 3. Load JobPosting
        var job = await jobPostingRepository.GetByIdAsync(request.JobPostingId, cancellationToken);
        if (job == null || job.OrganisationId != request.OrganisationId)
        {
            return JobCandidateMatchesResult.Failure(
                CandidateSearchErrorCodes.ValidationFailed,
                $"Job posting not found for ID {request.JobPostingId} in organisation {request.OrganisationId}.");
        }

        // 4. Generate prefilled candidate search filter from job requirements
        var roleIds = job.JobPostingRole.Select(r => ToGuid(r.RoleId)).ToList();
        var specIds = job.JobPostingRole.Where(r => r.SpecialisationId.HasValue).Select(r => ToGuid(r.SpecialisationId!.Value)).ToList();
        var primaryLocation = job.JobLocations.FirstOrDefault(l => l.IsPrimary) ?? job.JobLocations.FirstOrDefault();
        string? city = null;
        string? state = null;
        if (primaryLocation?.Geography != null)
        {
            if (primaryLocation.Geography.Type == GeographyType.City)
            {
                city = primaryLocation.Geography.Name;
            }
            if (primaryLocation.Geography.Type == GeographyType.State)
            {
                state = primaryLocation.Geography.Name;
            }
            else if (primaryLocation.Geography.Parent?.Type == GeographyType.State)
            {
                state = primaryLocation.Geography.Parent.Name;
            }
        }
        var geographyId = primaryLocation?.GeographyId;
        var minExperience = job.JobExperienceRequirements.Count > 0 ? job.JobExperienceRequirements.Max(e => e.MinMonths) : null;
        var skillIds = job.JobSkillRequirements.Select(s => ToGuid(s.SkillId)).ToList();
        var languageCodes = job.JobLanguageRequirements.Select(l => l.LanguageCode).ToList();
        var credentialTypeIds = job.JobCredentialRequirements.Select(c => ToGuid(c.CredentialTypeId)).ToList();

        var searchFilter = new CandidateSearchFilter(
            JobPostingId: job.Id,
            RoleIds: roleIds.Count > 0 ? roleIds : null,
            SpecialisationIds: specIds.Count > 0 ? specIds : null,
            City: city,
            State: state,
            GeographyId: geographyId,
            MinExperienceMonths: minExperience,
            SkillIds: skillIds.Count > 0 ? skillIds : null,
            LanguageCodes: languageCodes.Count > 0 ? languageCodes : null,
            CredentialTypeIds: credentialTypeIds.Count > 0 ? credentialTypeIds : null
        );

        var searchRequest = new CandidateSearchRequest(
            OrganisationId: request.OrganisationId,
            UserAccountId: request.UserAccountId,
            RoleIds: roleIds.Count > 0 ? roleIds : null,
            SpecialisationIds: specIds.Count > 0 ? specIds : null,
            City: city,
            State: state,
            GeographyId: geographyId,
            MinExperienceMonths: minExperience,
            SkillIds: skillIds.Count > 0 ? skillIds : null,
            LanguageCodes: languageCodes.Count > 0 ? languageCodes : null,
            CredentialTypeIds: credentialTypeIds.Count > 0 ? credentialTypeIds : null,
            First: request.First,
            After: request.After,
            Sort: request.Sort
        );

        // 5. Execute candidate search
        var searchResult = await candidateSearchService.SearchAsync(searchRequest, cancellationToken);
        if (!searchResult.IsSuccess || searchResult.Page == null)
        {
            return JobCandidateMatchesResult.Failure(
                searchResult.ErrorCode ?? "SEARCH_FAILED",
                searchResult.ErrorMessage ?? "Candidate search failed.");
        }

        // 6. Generate structured match explanations
        var matchedItems = searchResult.Page.Items.Select(candidate =>
        {
            var expMet = !minExperience.HasValue || candidate.ExperienceMonths >= minExperience.Value;
            var locMet = string.IsNullOrWhiteSpace(city) || (candidate.City != null && candidate.City.Equals(city, StringComparison.OrdinalIgnoreCase));
            
            var matchedSkillsList = new List<string>();
            var score = 50; // base score for role match
            if (expMet) score += 25;
            if (locMet) score += 25;

            var summary = $"Role: Matched | Experience: {(expMet ? "Met" : "Below required")} | Location: {(locMet ? "Met" : "Different")}";

            var explanation = new CandidateMatchExplanation(
                CandidateProfileId: candidate.CandidateProfileId,
                MatchScore: score,
                ExperienceMet: expMet,
                LocationMet: locMet,
                MatchedSkills: matchedSkillsList,
                Summary: summary
            );

            return new MatchedCandidateItem(candidate, explanation);
        }).ToList();

        var page = new JobCandidateMatchesPage(
            Items: matchedItems,
            TotalCount: searchResult.Page.TotalCount,
            PageInfo: searchResult.Page.PageInfo,
            JobTitle: job.Title,
            AppliedFilter: searchFilter
        );

        return JobCandidateMatchesResult.Success(page);
    }

    private static Guid ToGuid(long id)
    {
        var bytes = new byte[16];
        BitConverter.GetBytes(id).CopyTo(bytes, 0);
        return new Guid(bytes);
    }
}
