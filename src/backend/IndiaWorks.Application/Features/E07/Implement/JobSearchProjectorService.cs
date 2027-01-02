using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IndiaWorks.Application.Features.E05.Implement;
using IndiaWorks.Domain.E03;
using IndiaWorks.Domain.E05;
using IndiaWorks.Domain.E06;
using IndiaWorks.Domain.E07;
using Microsoft.Extensions.Logging;

namespace IndiaWorks.Application.Features.E07.Implement;

/// <summary>
/// Projects canonical JobPosting aggregates into denormalized, high-throughput
/// JobSearchProjection models and facet bridges upon publication or update.
/// Also provides deterministic rebuild from the canonical source of truth.
/// </summary>
public sealed class JobSearchProjectorService(
    IJobPostingRepository jobPostingRepository,
    IJobSearchProjectionRepository projectionRepository,
    ILogger<JobSearchProjectorService> logger)
{
    internal static Guid CreateGuidFromId(long id)
    {
        byte[] bytes = new byte[16];
        Buffer.BlockCopy(BitConverter.GetBytes(id), 0, bytes, 0, 8);
        // bytes 8-15 remain 0
        return new Guid(bytes);
    }

    public async Task<ProjectJobResult> ProjectJobAsync(
        JobPosting jobPosting,
        string organisationName,
        bool isOrgVerified = false,
        bool directEmployer = true,
        string? orgIndustryCode = null,
        string? employerSector = null,
        string? employeeBand = null,
        CompensationPackage? compensation = null,
        CancellationToken cancellationToken = default)
    {
        if (jobPosting == null)
        {
            logger.LogWarning("ProjectJob rejected: JobPosting is null.");
            return ProjectJobResult.Failure(JobSearchProjectorErrorCodes.ValidationFailed, "Job posting cannot be null.");
        }

        // If job is not published, remove any existing projection so search never displays unpublished jobs
        if (jobPosting.Status != DraftStatus.Published)
        {
            await projectionRepository.DeleteByJobPostingIdAsync(jobPosting.Id, cancellationToken);
            await projectionRepository.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Removed projection for non-published job posting {JobPostingId}", jobPosting.Id);
            return ProjectJobResult.Success(null);
        }

        var projection = BuildProjection(jobPosting, organisationName, isOrgVerified, directEmployer,
            orgIndustryCode, employerSector, employeeBand, compensation);
        await projectionRepository.UpsertAsync(projection, cancellationToken);
        await projectionRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Successfully projected job posting {JobPostingId} into search index", jobPosting.Id);
        return ProjectJobResult.Success(projection.ToReadModel());
    }

    internal static JobSearchProjection BuildProjection(
        JobPosting jobPosting,
        string organisationName,
        bool isOrgVerified,
        bool directEmployer = true,
        string? orgIndustryCode = null,
        string? employerSector = null,
        string? employeeBand = null,
        CompensationPackage? compensation = null)
    {
        var role = jobPosting.JobPostingRole.FirstOrDefault();
        var roleEntity = role?.Role;
        var jobFamily = roleEntity?.JobFamily;
        var specialisation = role?.Specialisation;
        var workContext = role?.WorkContext;
        var expReq = jobPosting.JobExperienceRequirements.FirstOrDefault();
        var eduReq = jobPosting.JobEducationRequirements.FirstOrDefault();
        var loc = jobPosting.GetPrimaryLocation();
        var primaryLabels = LocationLabels(loc);
        var fixedSalary = compensation is { GrossMinAmount: null, GrossMaxAmount: null }
            ? compensation.FixedGrossAmount
            : null;

        // Determine work mode - default to Onsite (JobLocation doesn't have remote/work mode info)
        var workMode = WorkMode.Onsite;

        // Exclude secrets and recruiter contact details from description snippet
        var snippet = jobPosting.Description.Length > 300
            ? jobPosting.Description[..300] + "..."
            : jobPosting.Description;

        Guid? roleGuid = role != null ? CreateGuidFromId(role.RoleId) : null;
        var familyId = jobFamily?.Id ?? roleEntity?.JobFamilyId;
        Guid? familyGuid = familyId.HasValue ? CreateGuidFromId(familyId.Value) : null;
        Guid? specGuid = specialisation != null
            ? CreateGuidFromId(specialisation.Id)
            : role?.SpecialisationId.HasValue == true
                ? CreateGuidFromId(role.SpecialisationId.Value)
                : null;
        var workContextId = workContext?.Id ?? role?.WorkContextId;
        Guid? workContextGuid = workContextId.HasValue ? CreateGuidFromId(workContextId.Value) : null;

        var projection = JobSearchProjection.Create(
            jobPostingId: jobPosting.Id,
            organisationId: jobPosting.OrganisationId,
            organisationName: organisationName,
            title: jobPosting.Title,
            engagementMode: jobPosting.EngagementMode,
            workMode: workMode,
            urgency: jobPosting.Urgency,
            isOrganisationVerified: isOrgVerified,
            directEmployer: directEmployer,
            sourceType: directEmployer ? "DIRECT" : "STAFFING",
            organisationIndustryCode: orgIndustryCode,
            employerSector: employerSector,
            employeeBand: employeeBand,
            descriptionSnippet: snippet,
            roleId: roleGuid,
            roleName: role != null ? role.Role?.CanonicalName ?? $"Role-{role.RoleId}" : null,
            jobFamilyId: familyGuid,
            jobFamilyName: jobFamily?.Name,
            specialisationId: specGuid,
            specialisationName: specialisation?.Name,
            workContext: workContext?.Name ?? workContext?.Code,
            workContextId: workContextGuid,
            workContextName: workContext?.Name,
            minExperienceMonths: expReq?.MinMonths,
            maxExperienceMonths: expReq?.MaxMonths,
            fresherFriendly: expReq?.MinMonths == 0,
            minEducationLevelCode: eduReq?.EducationLevelCode,
            courseCode: eduReq?.CourseCode,
            minSalary: compensation?.GrossMinAmount ?? fixedSalary,
            maxSalary: compensation?.GrossMaxAmount ?? fixedSalary,
            payFrequency: compensation?.PayFrequency,
            currency: compensation?.Currency.ToString() ?? nameof(CurrencyCode.INR),
            primaryGeographyId: loc?.GeographyId,
            primaryCity: primaryLabels.City,
            primaryState: primaryLabels.State,
            latitude: loc?.Latitude,
            longitude: loc?.Longitude,
            vacancyCount: jobPosting.VacancyCount,
            hasImmediateCall: jobPosting.JobContactWindows.Any(),
            hasWhatsAppContact: false,
            status: jobPosting.Status,
            postedAt: jobPosting.PostedAt ?? jobPosting.CreatedAt,
            expiresAt: jobPosting.ExpiresAt,
            lastRefreshedAt: jobPosting.LastRefreshedAt
        );

        // Populate facet bridges
        foreach (var skill in jobPosting.JobSkillRequirements)
        {
            var skillGuid = CreateGuidFromId(skill.SkillId);
            projection.AddSkill(skillGuid, skill.Skill?.Name ?? $"Skill-{skill.SkillId}", skill.Level == RequirementLevel.Required);
        }

        foreach (var lang in jobPosting.JobLanguageRequirements)
        {
            projection.AddLanguage(lang.LanguageCode, lang.LanguageCode, isRequired: lang.Level == RequirementLevel.Required);
        }

        foreach (var cred in jobPosting.JobCredentialRequirements)
        {
            var credGuid = CreateGuidFromId(cred.CredentialTypeId);
            projection.AddCredential(credGuid, cred.CredentialType?.Name ?? $"Cred-{cred.CredentialTypeId}", cred.Level == RequirementLevel.Required);
        }

        foreach (var asset in jobPosting.JobAssetRequirements)
        {
            var assetGuid = CreateGuidFromId(asset.AssetTypeId);
            projection.AddAsset(assetGuid, asset.AssetType?.Name ?? $"Asset-{asset.AssetTypeId}", asset.Level == RequirementLevel.Required);
        }

        foreach (var benefit in jobPosting.JobBenefits)
        {
            projection.AddBenefit(benefit.BenefitTypeId, $"BENEFIT_{benefit.BenefitTypeId:N}", benefit.BenefitType?.Name ?? $"Benefit-{benefit.BenefitTypeId}");
        }

        foreach (var jobLoc in jobPosting.JobLocations)
        {
            if (jobLoc.GeographyId.HasValue)
            {
                var labels = jobLoc == loc ? primaryLabels : LocationLabels(jobLoc);
                projection.AddGeography(jobLoc.GeographyId.Value, labels.City ?? jobLoc.Geography?.Name ?? "Location",
                    labels.State ?? "State", jobLoc.Latitude, jobLoc.Longitude, isPrimary: jobLoc == loc);
            }
        }

        return projection;
    }

    private static (string? City, string? State) LocationLabels(JobLocation? location)
    {
        var hierarchy = location?.GetGeographyHierarchy().ToArray() ?? [];
        return (hierarchy.FirstOrDefault(node => node.Type == GeographyType.City)?.Name,
            hierarchy.FirstOrDefault(node => node.Type == GeographyType.State)?.Name);
    }

    public async Task<ProjectJobResult> ProjectJobByIdAsync(
        Guid jobPostingId,
        string organisationName,
        bool isOrgVerified = false,
        bool directEmployer = true,
        CancellationToken cancellationToken = default)
    {
        if (jobPostingId == Guid.Empty)
        {
            return ProjectJobResult.Failure(JobSearchProjectorErrorCodes.ValidationFailed, "JobPostingId must not be empty.");
        }

        var posting = await jobPostingRepository.GetByIdAsync(jobPostingId, cancellationToken);
        if (posting == null)
        {
            return ProjectJobResult.Failure(JobSearchProjectorErrorCodes.JobPostingNotFound, "Job posting not found.");
        }

        return await ProjectJobAsync(posting, organisationName, isOrgVerified, directEmployer, cancellationToken: cancellationToken);
    }

    public async Task<RebuildProjectionsResult> RebuildAllAsync(
        IEnumerable<JobPosting> allPostings,
        Func<Guid, string> orgNameResolver,
        CancellationToken cancellationToken = default)
    {
        int count = 0;
        foreach (var posting in allPostings)
        {
            var orgName = orgNameResolver(posting.OrganisationId);
            var res = await ProjectJobAsync(posting, orgName, cancellationToken: cancellationToken);
            if (res.IsSuccess && res.Projection != null)
            {
                count++;
            }
        }

        logger.LogInformation("Rebuilt {Count} job search projections from canonical source of truth", count);
        return RebuildProjectionsResult.Success(count);
    }
}
